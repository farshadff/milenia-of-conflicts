using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AgeOfConflicts
{
    internal sealed class FordWaterContacts
    {
        private const int Width = 1024;
        private const int Height = 192;
        private const float RiverLength = 144f;
        private const float RiverWidth = 24f;
        private readonly List<Contact> contacts = new List<Contact>();

        private readonly struct Contact
        {
            public readonly Vector2 center, axis, radii;

            public Contact(Vector2 center, Vector2 axis, Vector2 radii)
            {
                this.center = center;
                this.axis = axis;
                this.radii = radii;
            }
        }

        internal void Add(Bounds rock, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            float elevation = FordLandscape.WaterElevation;
            float bottom = position.y + rock.min.y * scale.y;
            float top = position.y + rock.max.y * scale.y;
            if (top < elevation + 0.045f || bottom > elevation + 0.12f) return;

            float level = Mathf.InverseLerp(bottom, top, elevation);
            float width = Mathf.Lerp(0.96f, 0.47f, level * level);
            Vector3 center = position + rotation * Vector3.Scale(rock.center, scale);
            Vector3 right = rotation * Vector3.right;
            contacts.Add(new Contact(new Vector2(center.x, center.z), new Vector2(right.x, right.z).normalized,
                new Vector2(Mathf.Max(0.10f, rock.extents.x * scale.x * width),
                            Mathf.Max(0.10f, rock.extents.z * scale.z * width))));
        }

        internal Texture2D Save()
        {
            var pixels = new Color32[Width * Height];
            foreach (Contact contact in contacts) Accumulate(pixels, contact);
            var output = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true)
            {
                name = "Ford_Water_Contacts",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            output.SetPixels32(pixels);
            output.Apply(false);
            return SaveTexture(output);
        }

        internal static Texture2D CausticPattern()
        {
            const int size = 192;
            const int cells = 7;
            var seeds = new Vector2[cells * cells];
            var random = new System.Random(8926);
            for (int i = 0; i < seeds.Length; i++)
                seeds[i] = new Vector2(0.10f + (float)random.NextDouble() * 0.80f, 0.10f + (float)random.NextDouble() * 0.80f);

            var samples = new byte[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                float angle = 2f * Mathf.PI;
                var location = new Vector2(
                    u * cells + 0.20f * Mathf.Sin((u + v * 2f) * angle) + 0.08f * Mathf.Cos((3f * u - v) * angle),
                    v * cells + 0.23f * Mathf.Cos((u - v) * angle) + 0.12f * Mathf.Sin((u + 2f * v) * angle));
                int column = Mathf.FloorToInt(location.x);
                int row = Mathf.FloorToInt(location.y);
                float nearest = float.MaxValue;
                float second = float.MaxValue;
                for (int j = row - 1; j <= row + 1; j++)
                for (int i = column - 1; i <= column + 1; i++)
                {
                    int seedX = (i + cells) % cells;
                    int seedY = (j + cells) % cells;
                    Vector2 delta = new Vector2(i, j) + seeds[seedY * cells + seedX] - location;
                    float distance = delta.sqrMagnitude;
                    second = Mathf.Min(second, Mathf.Max(nearest, distance));
                    nearest = Mathf.Min(nearest, distance);
                }
                float edge = second - nearest;
                float filament = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.015f, 0.20f, edge));
                float halo = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.029f, 0.48f, edge));
                float focus = 0.70f + 0.30f * Mathf.Cos((2f * u + v) * angle);
                samples[y * size + x] = (byte)Mathf.RoundToInt((filament * 0.80f + halo * 0.20f) * focus * 255f);
            }

            var output = new Texture2D(size, size, TextureFormat.R8, true, true)
            {
                name = "Ford_Caustic_Pattern",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            output.SetPixelData(samples, 0);
            output.Apply();
            return SaveTexture(output);
        }

        private static Texture2D SaveTexture(Texture2D output)
        {
            string path = FordArtAssets.EnvironmentFolder + "/" + output.name + ".asset";
            var stored = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (stored == null)
            {
                AssetDatabase.CreateAsset(output, path);
                return output;
            }
            EditorUtility.CopySerialized(output, stored);
            EditorUtility.SetDirty(stored);
            UnityEngine.Object.DestroyImmediate(output);
            return stored;
        }

        private static void Accumulate(Color32[] pixels, Contact rock)
        {
            float radius = Mathf.Max(rock.radii.x, rock.radii.y);
            float reach = radius * 2.2f + 0.72f;
            float tail = radius * 2.6f + 0.82f;
            float minor = Mathf.Min(rock.radii.x, rock.radii.y);
            int x0 = Pixel(rock.center.x - reach, RiverLength, Width);
            int x1 = Pixel(rock.center.x + reach + tail, RiverLength, Width);
            int z0 = Pixel(rock.center.y - reach, RiverWidth, Height);
            int z1 = Pixel(rock.center.y + reach, RiverWidth, Height);
            Vector2 across = new Vector2(-rock.axis.y, rock.axis.x);

            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 delta = new Vector2(((x + 0.5f) / Width - 0.5f) * RiverLength,
                    ((z + 0.5f) / Height - 0.5f) * RiverWidth) - rock.center;
                Vector2 elliptical = new Vector2(Vector2.Dot(delta, rock.axis) / rock.radii.x,
                    Vector2.Dot(delta, across) / rock.radii.y);
                float ringDistance = Mathf.Abs(elliptical.magnitude - 1.13f) * minor;
                float ring = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.046f, 0.46f, ringDistance));

                float downstream = delta.x - radius * 0.49f;
                float progress = Mathf.InverseLerp(0f, tail, downstream);
                float wakeWidth = Mathf.Lerp(minor * 0.64f + 0.13f, minor * 0.34f + 0.07f, progress);
                float wave = downstream > 0f && downstream < tail
                    ? (1f - progress) * Mathf.Exp(-Mathf.Pow(delta.y / wakeWidth, 2f))
                    : 0f;
                int index = z * Width + x;
                Color32 value = pixels[index];
                value.r = Math.Max(value.r, (byte)Mathf.RoundToInt(ring * 255f));
                value.g = Math.Max(value.g, (byte)Mathf.RoundToInt(wave * 255f));
                value.a = 255;
                pixels[index] = value;
            }
        }

        private static int Pixel(float position, float extent, int resolution)
        {
            return Mathf.Clamp(Mathf.FloorToInt((position / extent + 0.5f) * resolution), 0, resolution - 1);
        }
    }
}
