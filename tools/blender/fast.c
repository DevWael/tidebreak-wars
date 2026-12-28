/* The slow loops of tools/blender: noise for the paint, and triangles drawn into the picture. fast.py compiles this by itself. */
#include <math.h>
#include <stdint.h>

static double lattice(int64_t x, int64_t y, int64_t z, int64_t seed) {
    int64_t h = (x * 374761393 + y * 668265263 + z * 2147483647 + seed * 974711) & 0x7FFFFFFF;
    h = ((h ^ (h >> 13)) * 1274126177) & 0x7FFFFFFF;
    return ((h ^ (h >> 16)) & 0xFFFF) / 65535.0;
}

/* The same as noise() in tools/make_models.py. */
void noise(const double *at, long count, double size, long seed, int octaves, double *out) {
#pragma omp parallel for if (count > 4000)
    for (long n = 0; n < count; n++) {
        double total = 0, weight = 0, share = 1, scale = 1;
        for (int o = 0; o < octaves; o++) {
            int64_t cell[3];
            double f[3], value = 0;
            for (int k = 0; k < 3; k++) {
                double p = at[n * 3 + k] / size * scale, low = floor(p), r = p - low;
                cell[k] = (int64_t)low, f[k] = r * r * (3 - 2 * r);
            }
            for (int c = 0; c < 8; c++) {
                int i = c & 1, j = c >> 1 & 1, k = c >> 2 & 1;
                value += lattice(cell[0] + i, cell[1] + j, cell[2] + k, seed + o) * (i ? f[0] : 1 - f[0]) * (j ? f[1] : 1 - f[1]) * (k ? f[2] : 1 - f[2]);
            }
            total += value * share, weight += share, share *= 0.5, scale *= 2;
        }
        out[n] = total / weight;
    }
}

/* uv: 6 numbers a triangle, in points of the picture. values: width numbers for each corner. A little more than the triangle is covered. */
void draw(const double *uv, const double *values, long count, int width, int side, float *out, unsigned char *known) {
    for (long t = 0; t < count; t++) {
        const double *p = uv + t * 6, *v = values + t * 3 * width;
        double area = (p[2] - p[0]) * (p[5] - p[1]) - (p[4] - p[0]) * (p[3] - p[1]);
        if (fabs(area) < 1e-9) continue;
        double low[2], high[2], edge = 0;
        for (int k = 0; k < 2; k++) {
            low[k] = fmin(p[k], fmin(p[k + 2], p[k + 4])), high[k] = fmax(p[k], fmax(p[k + 2], p[k + 4]));
        }
        for (int k = 0; k < 3; k++) edge = fmax(edge, hypot(p[(k * 2 + 2) % 6] - p[k * 2], p[(k * 2 + 3) % 6] - p[k * 2 + 1]));
        double slack = 0.55 * edge / fabs(area);
        for (int y = (int)fmax(0, floor(low[1] - 1)); y <= (int)fmin(side - 1, high[1] + 1); y++)
            for (int x = (int)fmax(0, floor(low[0] - 1)); x <= (int)fmin(side - 1, high[0] + 1); x++) {
                double a = x + 0.5 - p[0], b = y + 0.5 - p[1];
                double s = (a * (p[5] - p[1]) - b * (p[4] - p[0])) / area, q = (b * (p[2] - p[0]) - a * (p[3] - p[1])) / area, r = 1 - s - q;
                double least = fmin(s, fmin(q, r));
                long at = (long)y * side + x;
                if (least < -slack || (known[at] == 2) || (known[at] && least < 0)) continue;
                known[at] = least >= 0 ? 2 : 1;
                for (int k = 0; k < width; k++) out[at * width + k] = (float)(r * v[k] + s * v[width + k] + q * v[2 * width + k]);
            }
    }
}
