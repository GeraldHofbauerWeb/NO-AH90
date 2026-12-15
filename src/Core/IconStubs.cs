using System;

namespace NOAH90.Core
{
    // E4 (Seb, 2026-12-07): the AH-90's icon in the hangar and on the map is
    // the UH-90's with a stub on each side for the fuselage pylons. Shape
    // C1v4, picked by Seb from review pictures (0.13.1): C1 (0.12.2) made
    // 2 px longer at the rear and then moved 2 px forward, so the front edge
    // is at row 28 instead of 30 and the rear stays where C1 had it. C1v2
    // (+3 px at the rear) came within 2 px of the front rotor blade, C1v3
    // (+3 px, 3 px forward) started in row 27, where the fuselage is a shade
    // darker. 0.12.1 had C2 (rear row 40.5). 11 px out from the
    // fuselage, front edge straight, outer front corner rounded (radius 4),
    // rear edge swept back from row 37 at the tip to row 39 at the fuselage. The real
    // pylon (game model projected into the icon) spans columns 47.7 to 53 and
    // rows 32.5 to 42; the stub is drawn larger so it reads at icon size.
    //
    // Coordinates are continuous pixels of the UH-90's 128 x 128 icon,
    // top-left origin as an image viewer shows it. The left stub is defined,
    // the right one is its mirror image at x = 64 (the fuselage spans 52 to
    // 76 there). The stub reaches 2 px into the fuselage: the fuselage's
    // outline pixels are only partly bright and would show as a darker seam.
    public static class IconStubs
    {
        public const int IconSize = 128;
        public const float MirrorAxis = 64f;
        public const float Tip = 41f;
        public const float BodyEdge = 52f;
        public const float Reach = 54f;
        public const float Front = 28f;
        public const float RearAtTip = 37f;
        public const float RearAtBody = 39f;
        public const float FrontRadius = 4f;
        // Sub-pixel samples per axis for smooth edges.
        public const int Samples = 8;
        // Pixels that can be touched (image coordinates, x1 and y1 exclusive).
        public const int X0 = 40, Y0 = 27, X1 = 89, Y1 = 42;
        // A pixel on the fuselage to take the stub colour from.
        public const int SampleX = 63, SampleY = 60;

        public static float RearAt(float x)
        {
            if (x >= BodyEdge) return RearAtBody;
            return RearAtTip + (RearAtBody - RearAtTip) * (x - Tip) / (BodyEdge - Tip);
        }

        // Whether a point lies on a stub.
        public static bool Inside(float x, float y)
        {
            if (x >= MirrorAxis) x = 2 * MirrorAxis - x;
            if (x < Tip || x > Reach || y < Front || y > RearAt(x)) return false;
            float cx = Tip + FrontRadius, cy = Front + FrontRadius;
            if (x < cx && y < cy)
            {
                float dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy > FrontRadius * FrontRadius) return false;
            }
            return true;
        }

        // How much of a pixel the stubs cover, 0 to 1.
        public static float Coverage(int px, int py)
        {
            if (px < X0 || px >= X1 || py < Y0 || py >= Y1) return 0f;
            int hit = 0;
            for (int i = 0; i < Samples; i++)
                for (int j = 0; j < Samples; j++)
                    if (Inside(px + (i + 0.5f) / Samples, py + (j + 0.5f) / Samples)) hit++;
            return hit / (float)(Samples * Samples);
        }

        // The painted value of one colour channel: the brighter of the icon's
        // own and the stub's, so the fuselage stays as it is.
        public static float Blend(float existing, float stub, float coverage) => Math.Max(existing, stub * coverage);

        // Unity textures count rows from the bottom.
        public static int TextureRow(int imageRow, int height) => height - 1 - imageRow;
    }
}
