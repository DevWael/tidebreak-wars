/* How much of the sky each point of a model sees, for tools/shapes.py, which compiles this by itself. Rays against a tree of boxes. */
#include <math.h>
#include <stdlib.h>

typedef struct { float low[3], high[3]; int first, count; } Box; /* count 0: two boxes at first and first + 1 */
static const float *tri;
static int *order;
static Box *boxes;
static int used;

static void split(int n, int first, int count) {
    Box *b = &boxes[n];
    for (int k = 0; k < 3; k++) b->low[k] = 1e9f, b->high[k] = -1e9f;
    for (int i = first; i < first + count; i++)
        for (int c = 0; c < 3; c++)
            for (int k = 0; k < 3; k++) {
                float v = tri[order[i] * 9 + c * 3 + k];
                if (v < b->low[k]) b->low[k] = v;
                if (v > b->high[k]) b->high[k] = v;
            }
    b->first = first, b->count = count;
    if (count <= 4) return;
    int axis = 0;
    for (int k = 1; k < 3; k++) if (b->high[k] - b->low[k] > b->high[axis] - b->low[axis]) axis = k;
    float middle = 0;
    for (int i = first; i < first + count; i++) { const float *t = tri + order[i] * 9 + axis; middle += (t[0] + t[3] + t[6]) / 3; }
    middle /= count;
    int left = first;
    for (int i = first; i < first + count; i++) {
        const float *t = tri + order[i] * 9 + axis;
        if ((t[0] + t[3] + t[6]) / 3 < middle) { int o = order[i]; order[i] = order[left]; order[left++] = o; }
    }
    if (left == first || left == first + count) left = first + count / 2;
    int two = used;
    used += 2;
    b->first = two, b->count = 0;
    split(two, first, left - first);
    split(two + 1, left, first + count - left);
}

static float hit(const float *o, const float *d, float reach) {
    int stack[64], top = 0;
    float in[3] = {1 / d[0], 1 / d[1], 1 / d[2]};
    stack[top++] = 0;
    while (top) {
        const Box *b = &boxes[stack[--top]];
        float near = 0, far = reach;
        for (int k = 0; k < 3; k++) {
            float s = (b->low[k] - 1e-4f - o[k]) * in[k], e = (b->high[k] + 1e-4f - o[k]) * in[k];
            if (s > e) { float x = s; s = e; e = x; }
            if (s > near) near = s;
            if (e < far) far = e;
        }
        if (near > far) continue;
        if (!b->count) { stack[top++] = b->first; stack[top++] = b->first + 1; continue; }
        for (int i = b->first; i < b->first + b->count; i++) {
            const float *a = tri + order[i] * 9;
            float p[3], q[3], h[3], s[3], c[3];
            for (int k = 0; k < 3; k++) p[k] = a[3 + k] - a[k], q[k] = a[6 + k] - a[k], s[k] = o[k] - a[k];
            h[0] = d[1] * q[2] - d[2] * q[1], h[1] = d[2] * q[0] - d[0] * q[2], h[2] = d[0] * q[1] - d[1] * q[0];
            float det = p[0] * h[0] + p[1] * h[1] + p[2] * h[2];
            if (fabsf(det) < 1e-10f) continue;
            float u = (s[0] * h[0] + s[1] * h[1] + s[2] * h[2]) / det;
            if (u < 0 || u > 1) continue;
            c[0] = s[1] * p[2] - s[2] * p[1], c[1] = s[2] * p[0] - s[0] * p[2], c[2] = s[0] * p[1] - s[1] * p[0];
            float v = (d[0] * c[0] + d[1] * c[1] + d[2] * c[2]) / det;
            if (v < 0 || u + v > 1) continue;
            float t = (q[0] * c[0] + q[1] * c[1] + q[2] * c[2]) / det;
            if (t > 1e-3f && t < reach) reach = t;
        }
    }
    return reach;
}

/* local: rays around +z, spread like the light of the sky. ground: also light that comes back from it at height 0. */
void sky(const float *triangles, int count, const float *points, const float *normals, int many, const float *local, int rays, float reach, int ground, float *seen) {
    tri = triangles, used = 1;
    order = malloc(count * sizeof *order), boxes = malloc((2 * count + 2) * sizeof *boxes);
    for (int i = 0; i < count; i++) order[i] = i;
    split(0, 0, count);
#pragma omp parallel for schedule(dynamic, 64)
    for (int i = 0; i < many; i++) {
        const float *p = points + i * 3, *n = normals + i * 3;
        float a[3], b[3], o[3], x = fabsf(n[1]) < 0.9f ? 0 : 1, y = 1 - x, sum = 0;
        a[0] = n[1] * 0 - n[2] * y, a[1] = n[2] * x, a[2] = n[0] * y - n[1] * x;
        float l = sqrtf(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]) + 1e-9f;
        for (int k = 0; k < 3; k++) a[k] /= l, o[k] = p[k] + n[k] * 0.012f;
        b[0] = n[1] * a[2] - n[2] * a[1], b[1] = n[2] * a[0] - n[0] * a[2], b[2] = n[0] * a[1] - n[1] * a[0];
        for (int r = 0; r < rays; r++) {
            float d[3];
            for (int k = 0; k < 3; k++) { d[k] = local[r * 3] * a[k] + local[r * 3 + 1] * b[k] + local[r * 3 + 2] * n[k]; if (fabsf(d[k]) < 1e-7f) d[k] = 1e-7f; }
            float far = hit(o, d, reach), light = powf(far / reach, 0.6f);
            if (ground && d[1] < -0.02f && o[1] / -d[1] < far) {
                float down = o[1] / -d[1] / reach, most = 0.62f + 0.38f * (down < 0 ? 0 : down > 1 ? 1 : down);
                if (light > most) light = most;
            }
            sum += light;
        }
        seen[i] = sum / rays;
    }
    free(order), free(boxes);
}
