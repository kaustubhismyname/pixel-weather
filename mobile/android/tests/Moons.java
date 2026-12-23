package app.pixelweather;

import java.awt.image.BufferedImage;

/** Draws the moon through a month to tests/out/moons.png. */
final class Moons {
    public static void main(String[] a) throws Exception {
        HourEntry[] e = new HourEntry[25]; for (int i = 0; i < 25; i++) e[i] = new HourEntry(12, Sky.Clear, -1);
        BufferedImage o = new BufferedImage(4 * 420, 2 * 480, 1);
        for (int k = 0; k < 8; k++) {
            Day d = new Day(e, 7.2, 17.5, false); Scene s = new Scene(); Palette p = d.PaletteAt(1.5);
            s.Loop = 2.4; s.Moon = k == 4 ? 179 : 20 + k * 41; s.Render(d, p, 1.5, 0, 0, 0, false, 276);
            for (int y = 0; y < 480; y++) for (int x = 0; x < 416; x++) {
                int[] c = p.A[s.Idx[(y / 3 + 40) * Scene.CW + x / 3 + 60]];
                o.setRGB(k % 4 * 420 + x, k / 4 * 480 + y, c[0] << 16 | c[1] << 8 | c[2]);
            }
        }
        javax.imageio.ImageIO.write(o, "png", new java.io.File("tests/out/moons.png"));
        // Where it stands at some hours, beside the numbers of a 12 hour clock.
        double[] at = { 19.5, 20.5, 21.5, 22.5, 23.5, 0.5, 1.5, 2.5, 4, 5 };
        o = new BufferedImage(5 * 280, 2 * 200, 1);
        for (int k = 0; k < at.length; k++) {
            Day d = new Day(e, 7.2, 17.5, false); Scene s = new Scene(); Palette p = d.PaletteAt(at[k]);
            s.Loop = 2.4; s.MoonX = 59; s.Render(d, p, at[k], 0, 0, 0, false, Clock.left((int) at[k], false)); Clock.draw(s.Idx, (int) at[k], 30, false);
            for (int y = 0; y < 196; y++) for (int x = 0; x < Scene.CW; x++) {
                int[] c = p.Mix[s.Idx[y * Scene.CW + x]];
                o.setRGB(k % 5 * 280 + x, k / 5 * 200 + y, c[0] << 16 | c[1] << 8 | c[2]);
            }
        }
        javax.imageio.ImageIO.write(o, "png", new java.io.File("tests/out/moon-places.png"));
    }
}
