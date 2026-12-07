using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// 计分板数据仓库（Autoload）：负责战绩的内存列表与本地持久化。
// 其他节点只读它或调 AddScore，不直接碰文件。
public partial class ScoreStore : Node
{
    private const string SavePath = "user://ironsight_scores.json";
    private const int MaxEntries = 10;

    public static ScoreStore Instance { get; private set; } = null!;

    private readonly List<ScoreEntry> _entries = new();

    /// <summary>按得分降序排列的排行榜，只读视图。</summary>
    public IReadOnlyList<ScoreEntry> Entries => _entries;

    public override void _Ready()
    {
        Instance = this;
        Load();
    }

    /// <summary>写入一条战绩并落盘，满员时淘汰最低分。</summary>
    public void AddScore(string player, int score, int downed, int accuracy)
    {
        var entry = new ScoreEntry
        {
            Player = string.IsNullOrWhiteSpace(player) ? "Player" : player.Trim(),
            Score = score,
            Downed = downed,
            Accuracy = accuracy,
            Date = DateTime.Now.ToString("MM-dd HH:mm")
        };

        _entries.Add(entry);
        _entries.Sort((a, b) => b.Score.CompareTo(a.Score));
        if (_entries.Count > MaxEntries)
        {
            _entries.RemoveRange(MaxEntries, _entries.Count - MaxEntries);
        }

        Save();
    }

    /// <summary>清空排行榜。</summary>
    public void Clear()
    {
        _entries.Clear();
        Save();
    }

    /// <summary>最高分，无记录时为 0。</summary>
    public int BestScore => _entries.Count > 0 ? _entries[0].Score : 0;

    private void Load()
    {
        if (!Godot.FileAccess.FileExists(SavePath))
        {
            return;
        }

        using var file = Godot.FileAccess.Open(SavePath, Godot.FileAccess.ModeFlags.Read);
        if (file == null)
        {
            GD.PushWarning($"读取计分板失败：{Godot.FileAccess.GetOpenError()}");
            return;
        }

        var parsed = Json.ParseString(file.GetAsText());
        if (parsed.VariantType != Variant.Type.Dictionary)
        {
            GD.PushWarning("计分板文件格式异常，已忽略。");
            return;
        }

        var list = parsed.AsGodotDictionary()["entries"].AsGodotArray();
        _entries.Clear();
        foreach (var item in list)
        {
            var dict = item.AsGodotDictionary();
            _entries.Add(new ScoreEntry
            {
                Player = dict["player"].AsString(),
                Score = dict["score"].AsInt32(),
                // 兼容旧存档：早期字段名叫 kills
                Downed = dict.ContainsKey("downed") ? dict["downed"].AsInt32() : dict["kills"].AsInt32(),
                Accuracy = dict["accuracy"].AsInt32(),
                Date = dict["date"].AsString()
            });
        }

        _entries.Sort((a, b) => b.Score.CompareTo(a.Score));
    }

    private void Save()
    {
        var list = new Godot.Collections.Array();
        foreach (var entry in _entries)
        {
            list.Add(new Godot.Collections.Dictionary
            {
                { "player", entry.Player },
                { "score", entry.Score },
                { "downed", entry.Downed },
                { "accuracy", entry.Accuracy },
                { "date", entry.Date }
            });
        }

        var root = new Godot.Collections.Dictionary { { "entries", list } };
        using var file = Godot.FileAccess.Open(SavePath, Godot.FileAccess.ModeFlags.Write);
        if (file == null)
        {
            GD.PushWarning($"写入计分板失败：{Godot.FileAccess.GetOpenError()}");
            return;
        }

        file.StoreString(Json.Stringify(root));
    }
}

/// <summary>单条战绩记录。</summary>
public class ScoreEntry
{
    public string Player { get; set; } = "Player";
    public int Score { get; set; }
    public int Downed { get; set; }
    public int Accuracy { get; set; }
    public string Date { get; set; } = string.Empty;
}
