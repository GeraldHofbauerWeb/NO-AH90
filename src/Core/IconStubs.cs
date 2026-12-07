namespace NOAH90.Core
{
    // E4 (Seb, 2026-12-07, 0.12.0): the AH-90's icon in the hangar and on the
    // map is the UH-90's with two short stubs beside the fuselage for the
    // pylons. Seen from above the real pylons sit inside the hull outline, so
    // the stubs are stylised. They sit at the narrow waist between the two
    // blade crossings, where the pylons are (z about 0; icon rows 56 to 62).
    // Pixel rectangles in the UH-90's 128 x 128 icon, top-left origin as an
    // image viewer shows it: x0, y0 inclusive, x1, y1 exclusive.
    public static class IconStubs
    {
        public const int IconSize = 128;
        // The fuselage there spans columns 50 to 77 (game files, 0.34.6).
        public const int BodyLeft = 50, BodyRight = 77;
        public static readonly int[][] Rects =
        {
            new[] { 41, 57, 50, 63 },
            new[] { 78, 57, 87, 63 },
        };
        // A pixel on the fuselage to take the stub colour from.
        public const int SampleX = 63, SampleY = 60;

        // Unity textures count rows from the bottom.
        public static int TextureRow(int imageRow, int height) => height - 1 - imageRow;
    }
}
