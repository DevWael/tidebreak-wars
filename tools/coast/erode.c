// Rivers carve the coast of the conquest: water flows down from every point, and where much of it runs it cuts deep.
// The implicit way of Braun and Willett (2013): stable for any step. Built and called by land.py.
#include <stdlib.h>
#include <string.h>
#include <math.h>

typedef struct { float h; int at; } Item;
static void push(Item *heap, int *n, Item it) { int i = (*n)++; while (i > 0 && heap[(i - 1) / 2].h > it.h) { heap[i] = heap[(i - 1) / 2]; i = (i - 1) / 2; } heap[i] = it; }
static Item pop(Item *heap, int *n) { Item top = heap[0], last = heap[--(*n)]; int i = 0; for (;;) { int c = 2 * i + 1; if (c >= *n) break; if (c + 1 < *n && heap[c + 1].h < heap[c].h) c++; if (heap[c].h >= last.h) break; heap[i] = heap[c]; i = c; } heap[i] = last; return top; }

// h: heights. up: how fast the ground rises. hard: how well it withstands. area: comes back as the water that runs through each point.
void erode(int wide, int high, float *h, const float *up, const float *hard, float *area, int rounds, float step, float sea, float slip)
{
    int n = wide * high, dx[8] = {1, -1, 0, 0, 1, 1, -1, -1}, dy[8] = {0, 0, 1, -1, 1, -1, 1, -1};
    Item *heap = malloc(sizeof(Item) * n * 2);
    int *order = malloc(sizeof(int) * n), *to = malloc(sizeof(int) * n);
    char *seen = malloc(n);
    for (int r = 0; r < rounds; r++)
    {
        int size = 0, count = 0;
        memset(seen, 0, n);
        for (int i = 0; i < n; i++) { int x = i % wide, y = i / wide; if (h[i] <= sea || x == 0 || y == 0 || x == wide - 1 || y == high - 1) { seen[i] = 1; to[i] = i; push(heap, &size, (Item){h[i], i}); } }
        // From the sea upwards: every point drains to the one from which it was reached, so no lake is left.
        while (size > 0)
        {
            Item it = pop(heap, &size);
            order[count++] = it.at;
            int x = it.at % wide, y = it.at / wide;
            for (int k = 0; k < 8; k++)
            {
                int u = x + dx[k], v = y + dy[k], j = v * wide + u;
                if (u < 0 || v < 0 || u >= wide || v >= high || seen[j]) continue;
                seen[j] = 1; to[j] = it.at;
                if (h[j] <= it.h) h[j] = it.h + 0.0005f;
                push(heap, &size, (Item){h[j], j});
            }
        }
        for (int i = 0; i < n; i++) area[i] = 1;
        for (int k = n - 1; k >= 0; k--) if (to[order[k]] != order[k]) area[to[order[k]]] += area[order[k]];
        for (int k = 0; k < n; k++)
        {
            int i = order[k], j = to[i];
            if (i == j || h[i] <= sea) continue;
            float far = (i % wide != j % wide && i / wide != j / wide) ? 1.41421f : 1, f = step * hard[i] * powf(area[i], 0.45f) / far;
            float now = (h[i] + step * up[i] + f * h[j]) / (1 + f);
            if (now > h[j] + slip * far) now = h[j] + slip * far; // too steep: it slides
            h[i] = now;
        }
    }
    free(heap); free(order); free(to); free(seen);
}
