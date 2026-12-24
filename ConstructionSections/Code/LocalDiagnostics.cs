using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Game.Systems.ConstructionSections
{
  // One sink per loaded provider, shared by every colony. Never retain a world.
  internal sealed class LaunchLog
  {
    private const int Limit = 2 * 1024 * 1024;
    private const int MaxBuckets = 256;
    private const int DetailedQuota = 96;
    private const int WarningQuota = 12;
    private const int InfoQuota = 24;
    private static readonly Encoding Utf8 = new UTF8Encoding(false);
    private bool started;
    private string file;
    private int written;
    internal bool Detailed
    {
      get; private set;
    }
    internal string Status { get; private set; } = "NotStarted";

    // Only code-owned operation names are used as buckets. Never retain exceptions or worlds.
    private sealed class Bucket
    {
      internal readonly HashSet<string> Seen = new(StringComparer.Ordinal);
      internal int Repeated, Overflow;
    }
    private readonly Dictionary<string, Bucket> buckets = new(StringComparer.Ordinal);

    private static string Line(string text, int length)
    {
      var s = text.Substring(0, Math.Min(length, text.Length)).ToCharArray();
      for (int i = 0; i < s.Length; i++)
        if (char.IsControl(s[i]) || s[i] == '\u2028' || s[i] == '\u2029')
          s[i] = ' ';
      return new string(s);
    }

    internal void Event(string area, string message, bool warning)
    {
      if (message == null)
        return;
      lock (this)
      {
        if (file == null || written >= Limit)
          return;
        var key = (warning ? "WARN " : "INFO ") + area;
        if (!buckets.TryGetValue(key, out var bucket))
        {
          if (buckets.Count >= MaxBuckets)
            return;
          buckets.Add(key, bucket = new Bucket());
        }
        var text = Line(message, 660);
        if (bucket.Seen.Contains(text))
        {
          bucket.Repeated++;
          return;
        }
        var quota = Detailed ? DetailedQuota : (warning ? WarningQuota : InfoQuota);
        if (bucket.Seen.Count >= quota)
        {
          bucket.Overflow++;
          return;
        }
        bucket.Seen.Add(text);
        Write("[ConstructionSections] " + area + " · " + text, warning);
      }
    }

    internal void Failure(string area, Exception error)
    {
      if (error == null)
        return;
      lock (this)
      {
        if (file == null || written >= Limit)
          return;
        try
        {
          var cause = error.GetBaseException();
          string key = "FAIL " + area;
          if (buckets.TryGetValue(key, out var prior))
          {
            prior.Repeated++;
            return;
          }
          if (buckets.Count >= MaxBuckets)
            return;
          buckets.Add(key, new Bucket());
          var text = new StringBuilder("[ConstructionSections] ").Append(area).Append(" failed · ").Append(cause.GetType().Name);
          if (error is AggregateException)
            text.Append(" · multiple failures, verify rollback");
          // Omit messages, source locations, argument values and file names.
          try
          {
            var trace = new StackTrace(cause, false);
            for (int i = 0; i < Math.Min(trace.FrameCount, Detailed ? 10 : 4); i++)
            {
              var method = trace.GetFrame(i)?.GetMethod();
              if (method != null)
                text.Append(" > ").Append(method.DeclaringType?.Name).Append('.').Append(method.Name);
            }
          }
          catch (Exception) { }
          Write(text.ToString(), true);
        }
        catch (Exception) { Write("[ConstructionSections] Failure details unavailable", true); }
      }
    }

    internal void FinishWorld()
    {
      lock (this)
      {
        foreach (var pair in buckets)
        {
          var b = pair.Value;
          if (b.Repeated != 0 || b.Overflow != 0)
            Write("[ConstructionSections] Suppressed " + pair.Key + " repeats=" + b.Repeated + " overQuota=" + b.Overflow, false);
        }
        buckets.Clear();
      }
    }

    internal void Start(Func<string> mods, Action<string> announce)
    {
      lock (this)
      {
        if (started)
          return;
        started = true;
        string message;
        try
        {
          var root = mods();
          if (!System.IO.Path.IsPathRooted(root))
            throw new IOException();
          var folder = System.IO.Path.Combine(root, "ConstructionSections");
          if (!File.Exists(System.IO.Path.Combine(folder, "ModInfo.json")))
            folder = System.IO.Path.Combine(root, ".ConstructionSections");
          Directory.CreateDirectory(folder);
          if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0)
            throw new IOException();
          var path = System.IO.Path.Combine(folder, "Diagnostics.log");
          if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException();
          Detailed = File.Exists(System.IO.Path.Combine(folder, "Diagnostics.enabled"));
          var header = "Construction Sections 1.5.1 | " + DateTime.UtcNow.ToString("O") + Environment.NewLine;
          File.WriteAllText(path, header, Utf8);
          file = path;
          Status = "Available";
          written = Utf8.GetByteCount(header);
          if (Detailed)
            Write("[ConstructionSections] Detailed diagnostics enabled.", false);
          message = "[ConstructionSections] Diagnostics: Mods/" + System.IO.Path.GetFileName(folder) + "/Diagnostics.log";
        }
        catch (Exception) { Status = "Unavailable"; file = null; message = "[ConstructionSections] Local diagnostics unavailable."; }
        try
        {
          announce(message);
        }
        catch (Exception) { }
      }
    }

    internal void Write(string text, bool warning)
    {
      lock (this)
      {
        if (file == null || written >= Limit || text == null)
          return;
        try
        {
          string line = DateTime.UtcNow.ToString("HH:mm:ss.fff") + (warning ? " WARN " : " INFO ") +
            Line(text, 768) + Environment.NewLine;
          int bytes = Utf8.GetByteCount(line);
          if (written + bytes > Limit - 64)
          {
            File.AppendAllText(file, "Session log size limit reached." + Environment.NewLine, Utf8);
            Status = "LimitReached";
            written = Limit;
            return;
          }
          File.AppendAllText(file, line, Utf8);
          written += bytes;
        }
        catch (Exception) { Status = "WriteFailed"; file = null; }
      }
    }
  }
}

