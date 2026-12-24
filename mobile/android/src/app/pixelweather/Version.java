package app.pixelweather;

/** Compares version numbers. Its twin is in src/Update.cs: change both. */
final class Version {
    /** "v1.0.3" as "1.0.3"; null for anything that is not a plain version. */
    static String clean(String tag) {
        if (tag == null) return null;
        String s = tag.startsWith("v") ? tag.substring(1) : tag;
        return s.matches("[0-9]{1,5}(\\.[0-9]{1,5}){1,3}") ? s : null;
    }
    static boolean newer(String version, String than) {
        version = clean(version); than = clean(than);
        if (version == null || than == null) return false;
        String[] a = version.split("\\."), b = than.split("\\.");
        for (int i = 0; i < Math.max(a.length, b.length); i++) {
            int x = i < a.length ? Integer.parseInt(a[i]) : 0, y = i < b.length ? Integer.parseInt(b[i]) : 0;
            if (x != y) return x > y;
        }
        return false;
    }
}
