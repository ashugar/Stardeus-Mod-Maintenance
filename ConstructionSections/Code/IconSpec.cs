using System;
using System.IO;

namespace Game.Systems.ConstructionSections
{
  internal sealed class IconSpec
  {
    internal readonly string Owner, Path;
    private IconSpec(string owner, string path) { Owner = owner; Path = path; }

    internal static bool TryCreate(string owner, string path, out IconSpec icon)
    {
      icon = null;
      if (string.IsNullOrWhiteSpace(owner))
        return false;
      if (path == null)
        return true;
      if (path.Length > 160 || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        return false;
      foreach (var part in path.Split('/'))
      {
        if (part.Length == 0 || part[0] == '.' || part.EndsWith(".", StringComparison.Ordinal))
          return false;
        foreach (char c in part)
          if (!char.IsLetterOrDigit(c) && c != '-' && c != '_' && c != '.')
            return false;
        string stem = part.Split('.')[0].ToUpperInvariant();
        if (stem == "CON" || stem == "AUX" || stem == "PRN" || stem == "NUL" ||
            (stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) ||
              stem.StartsWith("LPT", StringComparison.Ordinal)) && char.IsDigit(stem[3])))
          return false;
      }
      icon = new IconSpec(owner, path);
      return true;
    }

    // Walk one validated segment at a time and never follow links inside a mod.
    internal byte[] Read(string root)
    {
      if (string.IsNullOrEmpty(root) || !System.IO.Path.IsPathRooted(root))
        return null;
      string file = System.IO.Path.GetFullPath(root);
      foreach (var part in Path.Split('/'))
      {
        file = System.IO.Path.Combine(file, part);
        if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
          return null;
      }
      using var stream = File.OpenRead(file);
      if (stream.Length < 45 || stream.Length > 262144)
        return null;
      using var reader = new BinaryReader(stream);
      var data = reader.ReadBytes((int)stream.Length);
      return data.Length == stream.Length && ValidHeader(data) ? data : null;
    }

    internal static bool ValidHeader(byte[] data)
    {
      if (data == null || data.Length < 33)
        return false;
      byte[] header = { 137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82 };
      for (int i = 0; i < header.Length; i++)
        if (data[i] != header[i])
          return false;
      bool Fits(int i) => data[i] == 0 && data[i+1] == 0 &&
        ((data[i+2] == 0 && data[i+3] > 0) || (data[i+2] == 1 && data[i+3] == 0));
      return Fits(16) && Fits(20);
    }
  }
}
