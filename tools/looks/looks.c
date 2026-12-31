// Development only. A layer between the game and the software renderer (lavapipe) that counts what one picture asks of a graphics card:
// for each shader and each pass how many points really ran, how many looks into pictures they took with the branches they took, how many
// corners were worked out, and how many bytes of the picture go between the card and its memory. The game needs no change for it, so old
// versions can be counted too. Used by tools/costs.py, explained in docs/speed.md. Only for lavapipe: there an address of the graphics
// card is an address of the program, so a shader can count into plain memory.
#define _GNU_SOURCE
#include <vulkan/vulkan.h>
#include <vulkan/vk_layer.h>
#include <spirv/unified1/spirv.h>
#include <pthread.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/mman.h>
#include <unistd.h>

#define EXPORT __attribute__((visibility("default")))
#define SLOTS 65536
#define HOME ((uint32_t *)0x100000000000ull)
typedef struct { uint32_t points, looks, corners, pad; } Slot;   // lies at HOME, the shaders add to it
typedef struct { char name[96], pass[96]; int used, colours, samples; } About;
static Slot *slots; static About about[SLOTS];
static pthread_mutex_t lock = PTHREAD_MUTEX_INITIALIZER;
static const char *folder;

// ---- small tables from a handle to what is known about it
typedef struct Item { uint64_t key; void *value; struct Item *next; } Item;
typedef struct { Item *at[4096]; } Table;
static Table modules, layouts, passes, images, views, frames, pipelines, buffers;
static void *find(Table *t, uint64_t key) { for (Item *i = t->at[(key * 0x9E3779B97F4A7C15ull) >> 52]; i; i = i->next) if (i->key == key) return i->value; return NULL; }
static void keep(Table *t, uint64_t key, void *value) {
    Item **at = &t->at[(key * 0x9E3779B97F4A7C15ull) >> 52];
    for (Item *i = *at; i; i = i->next) if (i->key == key) { i->value = value; return; }
    Item *i = malloc(sizeof *i); *i = (Item){key, value, *at}; *at = i;
}
#define LOCK pthread_mutex_lock(&lock)
#define FREE pthread_mutex_unlock(&lock)

typedef struct { uint32_t words; uint32_t code[]; } Module;
typedef struct { uint32_t wide, high; VkFormat format; int samples; } Image;
typedef struct { int count, colours, samples; VkAttachmentDescription a[16]; uint32_t resolves; } Pass;
typedef struct { int count; Image a[16]; uint32_t wide, high; } Frame;
typedef struct { char label[8][96]; int deep; } Buffer;
typedef struct { char name[96]; double loads, stores; int times; } Traffic;
static Traffic traffic[512]; static int streets;

static PFN_vkGetInstanceProcAddr next_instance; static PFN_vkGetDeviceProcAddr next_device;
static VkDevice device;
#define NEXT(name) PFN_##name go = (PFN_##name)next_device(device, #name)

static uint32_t bytes(VkFormat f) {
    if (f == VK_FORMAT_D16_UNORM || f == VK_FORMAT_R8G8_UNORM || f == VK_FORMAT_R16_SFLOAT) return 2;
    if (f == VK_FORMAT_R8_UNORM || f == VK_FORMAT_R8_UINT || f == VK_FORMAT_S8_UINT) return 1;
    if (f == VK_FORMAT_R16G16B16A16_SFLOAT || f == VK_FORMAT_R16G16B16A16_UNORM || f == VK_FORMAT_D32_SFLOAT_S8_UINT || f == VK_FORMAT_R32G32_SFLOAT) return 8;
    if (f == VK_FORMAT_R32G32B32A32_SFLOAT) return 16;
    return 4;
}

// ---- the shader learns to count
typedef struct { uint32_t *w; size_t n, room; } Out;
static void put(Out *o, uint32_t w) { if (o->n == o->room) o->w = realloc(o->w, (o->room = o->room * 2 + 64) * 4); o->w[o->n++] = w; }
#define OP(o, op, ...) do { uint32_t a_[] = {__VA_ARGS__}; put(o, ((sizeof a_ / 4 + 1) << 16) | (op)); for (size_t k_ = 0; k_ < sizeof a_ / 4; k_++) put(o, a_[k_]); } while (0)
typedef struct { uint32_t u32, ptr, pvar, var, one, zero, scope, sem, addr[3]; } Ids;
static void add(Out *o, uint32_t *bound, Ids *d, int which, uint32_t value) { uint32_t r = (*bound)++; OP(o, SpvOpAtomicIAdd, d->u32, r, d->addr[which], d->scope, d->sem, value); }
static void tell(Out *o, uint32_t *bound, Ids *d) { uint32_t v = (*bound)++; OP(o, SpvOpLoad, d->u32, v, d->var); add(o, bound, d, 1, v); OP(o, SpvOpStore, d->var, d->zero); }

/// Gives the code back that also counts into the slot, or NULL when nothing is to be done.
static uint32_t *teach(const Module *m, uint32_t slot, int early, const char *entry, size_t *size) {
    const uint32_t *w = m->code; size_t n = m->words;
    int model = -1; uint32_t main_ = 0;
    for (size_t i = 5; i < n; i += w[i] >> 16) if ((w[i] & 0xffff) == SpvOpEntryPoint && !strcmp((const char *)&w[i + 3], entry)) { model = w[i + 1]; main_ = w[i + 2]; }
    if (model != SpvExecutionModelFragment && model != SpvExecutionModelGLCompute && model != SpvExecutionModelVertex) return NULL;
    int has_early = 0, depth = 0;
    uint32_t u32 = 0;
    for (size_t i = 5; i < n; i += w[i] >> 16) {
        uint32_t op = w[i] & 0xffff;
        if (op == SpvOpExecutionMode && w[i + 2] == SpvExecutionModeEarlyFragmentTests) has_early = 1;
        if (op == SpvOpExecutionMode && w[i + 2] == SpvExecutionModeDepthReplacing) depth = 1;
        if (op == SpvOpTypeInt && w[i + 2] == 32 && w[i + 3] == 0) u32 = w[i + 1];
    }
    Out o = {0}; uint32_t bound = w[3];
    Ids d = {0};
    int new_u32 = !u32; d.u32 = u32 ? u32 : bound++;
    d.ptr = bound++; d.pvar = bound++; d.var = bound++; d.one = bound++; d.zero = bound++; d.scope = d.one; d.sem = d.zero;
    uint32_t pair = bound++, half[4], both[3]; for (int k = 0; k < 4; k++) half[k] = bound++; for (int k = 0; k < 3; k++) both[k] = bound++;
    for (int k = 0; k < 5; k++) put(&o, w[k]);
    if (o.w[1] < 0x00010300) o.w[1] = 0x00010300;
    int typed = 0, inside = 0, first = 0, capped = 0;
    uint64_t home = (uint64_t)(uintptr_t)&slots[slot];
    for (size_t i = 5; i < n; i += w[i] >> 16) {
        uint32_t op = w[i] & 0xffff, len = w[i] >> 16;
        if (op != SpvOpCapability && !capped) { capped = 1; OP(&o, SpvOpCapability, SpvCapabilityPhysicalStorageBufferAddresses); OP(&o, SpvOpExtension, 0x5f565053, 0x5f52484b, 0x73796870, 0x6c616369, 0x6f74735f, 0x65676172, 0x6675625f, 0x00726566); }
        if (op == SpvOpMemoryModel) { OP(&o, SpvOpMemoryModel, SpvAddressingModelPhysicalStorageBuffer64, w[i + 2]); continue; }
        if (op == SpvOpEntryPoint && w[1] >= 0x00010400) { put(&o, ((len + 1) << 16) | op); for (uint32_t k = 1; k < len; k++) put(&o, w[i + k]); put(&o, d.var); continue; }
        if (op == SpvOpFunction && !typed) {
            typed = 1;
            if (new_u32) OP(&o, SpvOpTypeInt, d.u32, 32, 0);
            OP(&o, SpvOpTypePointer, d.ptr, SpvStorageClassPhysicalStorageBuffer, d.u32);
            OP(&o, SpvOpTypePointer, d.pvar, SpvStorageClassPrivate, d.u32);
            OP(&o, SpvOpConstant, d.u32, d.one, 1); OP(&o, SpvOpConstant, d.u32, d.zero, 0);
            // A type may stand there only once: look for it.
            uint32_t two = 0; for (size_t j = 5; j < i; j += w[j] >> 16) if ((w[j] & 0xffff) == SpvOpTypeVector && w[j + 2] == d.u32 && w[j + 3] == 2) two = w[j + 1];
            if (two) pair = two; else OP(&o, SpvOpTypeVector, pair, d.u32, 2);
            for (int k = 0; k < 3; k++) OP(&o, SpvOpConstant, d.u32, half[k], (uint32_t)(home + 4 * k));
            OP(&o, SpvOpConstant, d.u32, half[3], (uint32_t)(home >> 32));
            for (int k = 0; k < 3; k++) OP(&o, SpvOpConstantComposite, pair, both[k], half[k], half[3]);
            OP(&o, SpvOpVariable, d.pvar, d.var, SpvStorageClassPrivate, d.zero);
        }
        if (op == SpvOpFunction) { inside = w[i + 2] == main_; first = 1; }
        // The address is made anew in each block that needs it: cheap, and always known there.
        #define ADDRESS(k) do { d.addr[k] = bound++; OP(&o, SpvOpBitcast, d.ptr, d.addr[k], both[k]); } while (0)
        if (first == 2 && op != SpvOpVariable && op != SpvOpLine && op != SpvOpNoLine) {
            first = 0;
            if (inside) { ADDRESS(0); ADDRESS(2); if (model != SpvExecutionModelVertex) OP(&o, SpvOpStore, d.var, d.zero); add(&o, &bound, &d, model == SpvExecutionModelVertex ? 2 : 0, d.one); }
        }
        if (first == 1 && op == SpvOpLabel) first = 2;
        int look = (op >= SpvOpImageSampleImplicitLod && op <= SpvOpImageRead) || (op >= SpvOpImageSparseSampleImplicitLod && op <= SpvOpImageSparseDrefGather);
        if (look && model != SpvExecutionModelVertex) { uint32_t v = bound++, s = bound++; OP(&o, SpvOpLoad, d.u32, v, d.var); OP(&o, SpvOpIAdd, d.u32, s, v, d.one); OP(&o, SpvOpStore, d.var, s); }
        if (model != SpvExecutionModelVertex && (op == SpvOpKill || op == SpvOpTerminateInvocation || op == SpvOpDemoteToHelperInvocation || (inside && op == SpvOpReturn))) { ADDRESS(1); tell(&o, &bound, &d); }
        for (uint32_t k = 0; k < len; k++) put(&o, w[i + k]);
        // After the last entry point the ways to run follow.
        uint32_t after = i + len < n ? w[i + len] & 0xffff : 0;
        if (model == SpvExecutionModelFragment && early && !has_early && !depth && op == SpvOpExecutionMode && after != SpvOpExecutionMode) { OP(&o, SpvOpExecutionMode, main_, SpvExecutionModeEarlyFragmentTests); has_early = 1; }
    }
    o.w[3] = bound; *size = o.n * 4;
    return o.w;
}

static int throws_away(const Module *m) { for (size_t i = 5; i < m->words; i += m->code[i] >> 16) { uint32_t op = m->code[i] & 0xffff; if (op == SpvOpKill || op == SpvOpDemoteToHelperInvocation || op == SpvOpTerminateInvocation) return 1; } return 0; }

static uint32_t slot_of(const Module *m, const char *salt, int more) {
    uint64_t h = 1469598103934665603ull ^ (more * 7919);
    for (uint32_t i = 0; i < m->words; i++) h = (h ^ m->code[i]) * 1099511628211ull;
    for (; *salt; salt++) h = (h ^ *salt) * 1099511628211ull;
    h ^= h >> 31;
    return (uint32_t)(h % (SLOTS - 1)) + 1; // the same in each run, so that the store of finished shaders helps
}

// ---- what is hooked
static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateShaderModule(VkDevice v, const VkShaderModuleCreateInfo *c, const VkAllocationCallbacks *a, VkShaderModule *out) {
    NEXT(vkCreateShaderModule); VkResult r = go(v, c, a, out);
    if (r == VK_SUCCESS) { Module *m = malloc(sizeof *m + c->codeSize); m->words = c->codeSize / 4; memcpy(m->code, c->pCode, c->codeSize); LOCK; keep(&modules, (uint64_t)*out, m); FREE; }
    return r;
}
static VkShaderModule taught(VkDevice v, VkPipelineShaderStageCreateInfo *s, const char *name, int kind, int early, int colours, int samples, uint32_t *slot) {
    Module *m = NULL;
    LOCK; if (s->module) m = find(&modules, (uint64_t)s->module); FREE;
    Module *own = NULL;
    if (!m) for (const VkBaseInStructure *p = s->pNext; p; p = p->pNext) if (p->sType == VK_STRUCTURE_TYPE_SHADER_MODULE_CREATE_INFO) { const VkShaderModuleCreateInfo *c = (const void *)p; own = m = malloc(sizeof *m + c->codeSize); m->words = c->codeSize / 4; memcpy(m->code, c->pCode, c->codeSize); }
    if (!m) return VK_NULL_HANDLE;
    *slot = slot_of(m, name, kind);
    if (s->stage == VK_SHADER_STAGE_FRAGMENT_BIT && !early && !throws_away(m)) early = 1;
    size_t size; uint32_t *code = teach(m, *slot, early, s->pName, &size);
    VkShaderModule made = VK_NULL_HANDLE;
    if (code) {
        NEXT(vkCreateShaderModule);
        if (getenv("LOOKS_KEEP")) { char f[300]; snprintf(f, sizeof f, "%s/%u.spv", folder, *slot); FILE *o = fopen(f, "wb"); if (o) { fwrite(code, 1, size, o); fclose(o); } }
        if (go(v, &(VkShaderModuleCreateInfo){VK_STRUCTURE_TYPE_SHADER_MODULE_CREATE_INFO, NULL, 0, size, code}, NULL, &made) != VK_SUCCESS) made = VK_NULL_HANDLE;
        free(code);
        About *b = &about[*slot];
        if (!b->used) { snprintf(b->name, sizeof b->name, "%s%s", name, throws_away(m) ? " !" : ""); b->colours = colours; b->samples = samples; b->used = 1; }
    }
    free(own);
    return made;
}
static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateGraphicsPipelines(VkDevice v, VkPipelineCache cache, uint32_t n, const VkGraphicsPipelineCreateInfo *c, const VkAllocationCallbacks *a, VkPipeline *out) {
    NEXT(vkCreateGraphicsPipelines); VkResult last = VK_SUCCESS;
    for (uint32_t k = 0; k < n; k++) {
        VkGraphicsPipelineCreateInfo one = c[k]; VkPipelineShaderStageCreateInfo stages[8]; VkShaderModule made[8] = {0}; uint32_t *slot = calloc(4, 4);
        LOCK; const char *name = find(&layouts, (uint64_t)one.layout); Pass *p = find(&passes, (uint64_t)one.renderPass); FREE;
        int colours = one.pColorBlendState ? one.pColorBlendState->attachmentCount : 0, samples = one.pMultisampleState ? one.pMultisampleState->rasterizationSamples : 1;
        int writes = one.pDepthStencilState && one.pDepthStencilState->depthWriteEnable, sees = 0;
        for (int i = 0; i < colours; i++) sees |= one.pColorBlendState->pAttachments[i].blendEnable;
        for (uint32_t i = 0; i < one.stageCount && i < 8; i++) {
            stages[i] = one.pStages[i]; uint32_t s = 0;
            made[i] = taught(v, &stages[i], name ? name : "?", colours * 100 + samples + sees * 1000 + (p ? p->count * 10000 : 0), colours > 0 || !writes, colours, samples, &s);
            if (made[i]) { stages[i].module = made[i]; stages[i].pNext = NULL; slot[i < 4 ? i : 3] = s; }
        }
        one.pStages = stages; one.flags &= ~VK_PIPELINE_CREATE_FAIL_ON_PIPELINE_COMPILE_REQUIRED_BIT;
        VkResult r = go(v, cache, 1, &one, a, &out[k]); if (r != VK_SUCCESS) last = r;
        for (int i = 0; i < 8; i++) if (made[i]) ((PFN_vkDestroyShaderModule)next_device(device, "vkDestroyShaderModule"))(v, made[i], NULL);
        LOCK; keep(&pipelines, (uint64_t)out[k], slot); FREE;
    }
    return last;
}
static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateComputePipelines(VkDevice v, VkPipelineCache cache, uint32_t n, const VkComputePipelineCreateInfo *c, const VkAllocationCallbacks *a, VkPipeline *out) {
    NEXT(vkCreateComputePipelines); VkResult last = VK_SUCCESS;
    for (uint32_t k = 0; k < n; k++) {
        VkComputePipelineCreateInfo one = c[k]; uint32_t *slot = calloc(4, 4);
        LOCK; const char *name = find(&layouts, (uint64_t)one.layout); FREE;
        VkShaderModule made = taught(v, &one.stage, name ? name : "?", 7, 0, -1, 1, &slot[0]);
        if (made) { one.stage.module = made; one.stage.pNext = NULL; }
        VkResult r = go(v, cache, 1, &one, a, &out[k]); if (r != VK_SUCCESS) last = r;
        if (made) ((PFN_vkDestroyShaderModule)next_device(device, "vkDestroyShaderModule"))(v, made, NULL);
        LOCK; keep(&pipelines, (uint64_t)out[k], slot); FREE;
    }
    return last;
}
static VKAPI_ATTR VkResult VKAPI_CALL L_vkSetDebugUtilsObjectNameEXT(VkDevice v, const VkDebugUtilsObjectNameInfoEXT *i) {
    if (i->pObjectName && (i->objectType == VK_OBJECT_TYPE_PIPELINE_LAYOUT || getenv("LOOKS_NAMES"))) { if (getenv("LOOKS_NAMES")) fprintf(stderr, "NAME %d %s\n", i->objectType, i->pObjectName); if (i->objectType == VK_OBJECT_TYPE_PIPELINE_LAYOUT) { LOCK; keep(&layouts, i->objectHandle, strndup(i->pObjectName, 90)); FREE; } }
    PFN_vkSetDebugUtilsObjectNameEXT go = (PFN_vkSetDebugUtilsObjectNameEXT)next_device(device, "vkSetDebugUtilsObjectNameEXT"); return go ? go(v, i) : VK_SUCCESS;
}
static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateImage(VkDevice v, const VkImageCreateInfo *c, const VkAllocationCallbacks *a, VkImage *out) {
    NEXT(vkCreateImage); VkResult r = go(v, c, a, out);
    if (r == VK_SUCCESS) { Image *i = malloc(sizeof *i); *i = (Image){c->extent.width, c->extent.height, c->format, c->samples}; LOCK; keep(&images, (uint64_t)*out, i); FREE; } return r;
}
static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateImageView(VkDevice v, const VkImageViewCreateInfo *c, const VkAllocationCallbacks *a, VkImageView *out) {
    NEXT(vkCreateImageView); VkResult r = go(v, c, a, out);
    if (r == VK_SUCCESS) { LOCK; Image *of = find(&images, (uint64_t)c->image), *i = malloc(sizeof *i); *i = of ? *of : (Image){0, 0, c->format, 1}; keep(&views, (uint64_t)*out, i); FREE; } return r;
}
static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateFramebuffer(VkDevice v, const VkFramebufferCreateInfo *c, const VkAllocationCallbacks *a, VkFramebuffer *out) {
    NEXT(vkCreateFramebuffer); VkResult r = go(v, c, a, out);
    if (r == VK_SUCCESS) { Frame *f = calloc(1, sizeof *f); f->count = c->attachmentCount > 16 ? 16 : c->attachmentCount; f->wide = c->width; f->high = c->height; LOCK; for (int k = 0; k < f->count; k++) { Image *i = c->pAttachments ? find(&views, (uint64_t)c->pAttachments[k]) : NULL; if (i) f->a[k] = *i; } keep(&frames, (uint64_t)*out, f); FREE; } return r;
}
static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateRenderPass(VkDevice v, const VkRenderPassCreateInfo *c, const VkAllocationCallbacks *a, VkRenderPass *out) {
    NEXT(vkCreateRenderPass); VkResult r = go(v, c, a, out);
    if (r == VK_SUCCESS) { Pass *p = calloc(1, sizeof *p); p->count = c->attachmentCount > 16 ? 16 : c->attachmentCount; for (int k = 0; k < p->count; k++) p->a[k] = c->pAttachments[k]; LOCK; keep(&passes, (uint64_t)*out, p); FREE; } return r;
}
static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateRenderPass2KHR(VkDevice v, const VkRenderPassCreateInfo2 *c, const VkAllocationCallbacks *a, VkRenderPass *out) {
    PFN_vkCreateRenderPass2KHR go = (PFN_vkCreateRenderPass2KHR)next_device(device, "vkCreateRenderPass2KHR"); if (!go) go = (PFN_vkCreateRenderPass2KHR)next_device(device, "vkCreateRenderPass2");
    VkResult r = go(v, c, a, out);
    if (r == VK_SUCCESS) { Pass *p = calloc(1, sizeof *p); p->count = c->attachmentCount > 16 ? 16 : c->attachmentCount; for (int k = 0; k < p->count; k++) { const VkAttachmentDescription2 *s = &c->pAttachments[k]; p->a[k] = (VkAttachmentDescription){0, s->format, s->samples, s->loadOp, s->storeOp, s->stencilLoadOp, s->stencilStoreOp, s->initialLayout, s->finalLayout}; } LOCK; keep(&passes, (uint64_t)*out, p); FREE; } return r;
}
static Buffer *buffer(VkCommandBuffer b) { Buffer *f = find(&buffers, (uint64_t)b); if (!f) keep(&buffers, (uint64_t)b, f = calloc(1, sizeof *f)); return f; }
static const char *label(Buffer *b) { return b->deep > 0 ? b->label[(b->deep > 8 ? 8 : b->deep) - 1] : "-"; }
static VKAPI_ATTR VkResult VKAPI_CALL L_vkBeginCommandBuffer(VkCommandBuffer b, const VkCommandBufferBeginInfo *i) { LOCK; buffer(b)->deep = 0; FREE; NEXT(vkBeginCommandBuffer); return go(b, i); }
static VKAPI_ATTR void VKAPI_CALL L_vkCmdBeginDebugUtilsLabelEXT(VkCommandBuffer b, const VkDebugUtilsLabelEXT *l) {
    LOCK; Buffer *f = buffer(b); if (f->deep < 8) snprintf(f->label[f->deep], 96, "%s", l->pLabelName); f->deep++; FREE;
    PFN_vkCmdBeginDebugUtilsLabelEXT go = (PFN_vkCmdBeginDebugUtilsLabelEXT)next_device(device, "vkCmdBeginDebugUtilsLabelEXT"); if (go) go(b, l);
}
static VKAPI_ATTR void VKAPI_CALL L_vkCmdEndDebugUtilsLabelEXT(VkCommandBuffer b) {
    LOCK; Buffer *f = buffer(b); if (f->deep > 0) f->deep--; FREE;
    PFN_vkCmdEndDebugUtilsLabelEXT go = (PFN_vkCmdEndDebugUtilsLabelEXT)next_device(device, "vkCmdEndDebugUtilsLabelEXT"); if (go) go(b);
}
static void begin(VkCommandBuffer b, const VkRenderPassBeginInfo *i) {
    LOCK; Pass *p = find(&passes, (uint64_t)i->renderPass); Frame *f = find(&frames, (uint64_t)i->framebuffer); const char *name = label(buffer(b));
    if (p && f) {
        char full[96]; snprintf(full, sizeof full, "%s", name);
        double loads = 0, stores = 0, area = (double)i->renderArea.extent.width * i->renderArea.extent.height;
        for (int k = 0; k < p->count; k++) {
            double all = area * bytes(p->a[k].format) * p->a[k].samples;
            if (p->a[k].loadOp == VK_ATTACHMENT_LOAD_OP_LOAD) loads += all;
            if (p->a[k].storeOp == VK_ATTACHMENT_STORE_OP_STORE) stores += all;
        }
        int t = 0; while (t < streets && strcmp(traffic[t].name, full)) t++;
        if (t == streets && streets < 511) snprintf(traffic[streets++].name, 96, "%s", full);
        traffic[t].loads += loads; traffic[t].stores += stores; traffic[t].times++;
    }
    FREE;
}
static VKAPI_ATTR void VKAPI_CALL L_vkCmdBeginRenderPass(VkCommandBuffer b, const VkRenderPassBeginInfo *i, VkSubpassContents c) { begin(b, i); NEXT(vkCmdBeginRenderPass); go(b, i, c); }
static VKAPI_ATTR void VKAPI_CALL L_vkCmdBeginRenderPass2KHR(VkCommandBuffer b, const VkRenderPassBeginInfo *i, const VkSubpassBeginInfo *c) { begin(b, i); PFN_vkCmdBeginRenderPass2KHR go = (PFN_vkCmdBeginRenderPass2KHR)next_device(device, "vkCmdBeginRenderPass2KHR"); if (!go) go = (PFN_vkCmdBeginRenderPass2KHR)next_device(device, "vkCmdBeginRenderPass2"); go(b, i, c); }
static VKAPI_ATTR void VKAPI_CALL L_vkCmdBindPipeline(VkCommandBuffer b, VkPipelineBindPoint at, VkPipeline p) {
    LOCK; uint32_t *s = find(&pipelines, (uint64_t)p); if (s) { const char *l = label(buffer(b)); for (int k = 0; k < 4; k++) if (s[k]) snprintf(about[s[k]].pass, 96, "%s", l); } FREE;
    NEXT(vkCmdBindPipeline); go(b, at, p);
}

/// The game writes a name into FOLDER/ask. The picture after that is counted, alone, and FOLDER/NAME.txt says what it was.
static VKAPI_ATTR VkResult VKAPI_CALL L_vkQueuePresentKHR(VkQueue q, const VkPresentInfoKHR *i) {
    static char name[128]; static int state;
    PFN_vkQueueWaitIdle rest = (PFN_vkQueueWaitIdle)next_device(device, "vkQueueWaitIdle");
    char path[300]; snprintf(path, sizeof path, "%s/ask", folder);
    if (state) {
        rest(q); LOCK;
        char tmp[340], done[320]; snprintf(done, sizeof done, "%s/%s.txt", folder, name); snprintf(tmp, sizeof tmp, "%s.part", done);
        FILE *o = fopen(tmp, "w");
        for (int k = 0; o && k < SLOTS; k++) if (about[k].used && (slots[k].points || slots[k].corners)) fprintf(o, "S\t%s\t%s\t%d\t%d\t%u\t%u\t%u\n", about[k].name, about[k].pass, about[k].colours, about[k].samples, slots[k].points, slots[k].looks, slots[k].corners);
        for (int k = 0; o && k < streets; k++) if (traffic[k].times) fprintf(o, "T\t%s\t%d\t%.0f\t%.0f\n", traffic[k].name, traffic[k].times, traffic[k].loads, traffic[k].stores);
        if (o) fclose(o); rename(tmp, done); state = 0; FREE;
    } else if (folder && access(path, F_OK) == 0) {
        FILE *a = fopen(path, "r"); if (a && fgets(name, sizeof name, a)) { name[strcspn(name, "\n")] = 0; state = 1; } if (a) fclose(a); unlink(path);
        rest(q); LOCK; memset(slots, 0, SLOTS * sizeof(Slot)); for (int k = 0; k < streets; k++) traffic[k].loads = traffic[k].stores = traffic[k].times = 0; FREE;
    }
    NEXT(vkQueuePresentKHR); return go(q, i);
}

static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateInstance(const VkInstanceCreateInfo *c, const VkAllocationCallbacks *a, VkInstance *out) {
    VkLayerInstanceCreateInfo *l = (void *)c->pNext; while (l && !(l->sType == VK_STRUCTURE_TYPE_LOADER_INSTANCE_CREATE_INFO && l->function == VK_LAYER_LINK_INFO)) l = (void *)l->pNext;
    next_instance = l->u.pLayerInfo->pfnNextGetInstanceProcAddr; l->u.pLayerInfo = l->u.pLayerInfo->pNext;
    folder = getenv("LOOKS_FOLDER");
    if (!slots) { slots = mmap(HOME, SLOTS * sizeof(Slot), PROT_READ | PROT_WRITE, MAP_PRIVATE | MAP_ANONYMOUS | MAP_FIXED_NOREPLACE, -1, 0); if (slots == MAP_FAILED) { perror("looks"); exit(1); } }
    return ((PFN_vkCreateInstance)next_instance(NULL, "vkCreateInstance"))(c, a, out);
}
static VkInstance dummy;
static VKAPI_ATTR VkResult VKAPI_CALL L_vkCreateDevice(VkPhysicalDevice p, const VkDeviceCreateInfo *c, const VkAllocationCallbacks *a, VkDevice *out) {
    VkLayerDeviceCreateInfo *l = (void *)c->pNext; while (l && !(l->sType == VK_STRUCTURE_TYPE_LOADER_DEVICE_CREATE_INFO && l->function == VK_LAYER_LINK_INFO)) l = (void *)l->pNext;
    PFN_vkGetInstanceProcAddr inst = l->u.pLayerInfo->pfnNextGetInstanceProcAddr; next_device = l->u.pLayerInfo->pfnNextGetDeviceProcAddr; l->u.pLayerInfo = l->u.pLayerInfo->pNext;
    VkResult r = ((PFN_vkCreateDevice)inst(dummy, "vkCreateDevice"))(p, c, a, out); device = *out; return r;
}

#define HOOKS X(vkCreateShaderModule) X(vkCreateGraphicsPipelines) X(vkCreateComputePipelines) X(vkSetDebugUtilsObjectNameEXT) X(vkCreateImage) X(vkCreateImageView) X(vkCreateFramebuffer) X(vkCreateRenderPass) X(vkCreateRenderPass2KHR) \
    X(vkBeginCommandBuffer) X(vkCmdBeginDebugUtilsLabelEXT) X(vkCmdEndDebugUtilsLabelEXT) X(vkCmdBeginRenderPass) X(vkCmdBeginRenderPass2KHR) X(vkCmdBindPipeline) X(vkQueuePresentKHR)
static PFN_vkVoidFunction hook(const char *n) {
#define X(f) if (!strcmp(n, #f)) return (PFN_vkVoidFunction)L_##f;
    HOOKS
#undef X
    if (!strcmp(n, "vkCreateRenderPass2")) return (PFN_vkVoidFunction)L_vkCreateRenderPass2KHR;
    if (!strcmp(n, "vkCmdBeginRenderPass2")) return (PFN_vkVoidFunction)L_vkCmdBeginRenderPass2KHR;
    return NULL;
}
EXPORT VKAPI_ATTR PFN_vkVoidFunction VKAPI_CALL looks_device(VkDevice v, const char *n) { if (!strcmp(n, "vkGetDeviceProcAddr")) return (PFN_vkVoidFunction)looks_device; PFN_vkVoidFunction h = hook(n), real = next_device(v, n); return h && real ? h : real; }
EXPORT VKAPI_ATTR PFN_vkVoidFunction VKAPI_CALL looks_instance(VkInstance v, const char *n) {
    if (v) dummy = v;
    if (!strcmp(n, "vkGetInstanceProcAddr")) return (PFN_vkVoidFunction)looks_instance;
    if (!strcmp(n, "vkGetDeviceProcAddr")) return (PFN_vkVoidFunction)looks_device;
    if (!strcmp(n, "vkCreateInstance")) return (PFN_vkVoidFunction)L_vkCreateInstance;
    if (!strcmp(n, "vkCreateDevice")) return (PFN_vkVoidFunction)L_vkCreateDevice;
    // The names of things (debug utils) are asked of the instance.
    PFN_vkVoidFunction h = hook(n); if (h) return h;
    return next_instance ? next_instance(v, n) : NULL;
}
EXPORT VKAPI_ATTR VkResult VKAPI_CALL vkNegotiateLoaderLayerInterfaceVersion(VkNegotiateLayerInterface *i) {
    if (i->loaderLayerInterfaceVersion > 2) i->loaderLayerInterfaceVersion = 2;
    i->pfnGetInstanceProcAddr = looks_instance; i->pfnGetDeviceProcAddr = looks_device; i->pfnGetPhysicalDeviceProcAddr = NULL; return VK_SUCCESS;
}
