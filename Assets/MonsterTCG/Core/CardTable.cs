using System;
using System.Collections.Generic;
using System.Text;

namespace MonsterTCG.Core
{
    // Applies the card and Tamer CSV tables (Resources/MonsterTCG/MonsterTCG_Cards.csv and
    // MonsterTCG_Tamers.csv) over the definitions registered in code.
    //
    // The CSV owns names, descriptions and numbers. Effects stay in code (Cards/SampleCards.cs), so a
    // new card needs a code entry with the same ID before its CSV row does anything.
    public static class CardTable
    {
        public const string CardsResource = "MonsterTCG/MonsterTCG_Cards";
        public const string TamersResource = "MonsterTCG/MonsterTCG_Tamers";

        // Returns one message per problem found; rows with problems are skipped or partly applied.
        public static List<string> ApplyCards(string csv)
        {
            CardDb.EnsureLoaded();
            var warnings = new List<string>();
            var seen = new HashSet<string>();
            foreach (Dictionary<string, string> row in Rows(csv, warnings, "Cards"))
            {
                string id = Get(row, "ID");
                if (string.IsNullOrEmpty(id))
                    continue;
                CardDef d = CardDb.Find(id);
                if (d == null)
                {
                    warnings.Add($"Cards: '{id}' has no definition in code; row ignored.");
                    continue;
                }
                if (!seen.Add(id))
                {
                    warnings.Add($"Cards: '{id}' is listed twice; later row wins.");
                }
                string where = "Cards " + id;
                if (!TryEnum(Get(row, "Type"), out CardType type) || type != d.Type)
                {
                    warnings.Add($"{where}: Type '{Get(row, "Type")}' doesn't match the code ({d.Type}); row ignored.");
                    continue;
                }

                string name = Get(row, "Name");
                if (!string.IsNullOrEmpty(name))
                    d.Name = name;
                d.Text = Get(row, "Description") ?? "";
                d.Cost = Int(row, "Cost", d.Cost, where, warnings);
                d.Collectible = Bool(row, "Collectible", d.Collectible, where, warnings);
                if (TryEnumOrBlank(Get(row, "Rarity"), out Rarity rarity, where, "Rarity", warnings))
                    d.Rarity = rarity;

                if (d.IsSpell)
                    continue;
                d.Attack = Int(row, "Attack", d.Attack, where, warnings);
                d.Health = Int(row, "Health", d.Health, where, warnings);
                List<Keyword> keywords = EnumList<Keyword>(Get(row, "Keywords"), where, "Keywords", warnings);
                if (keywords != null)
                    d.Keywords = keywords;

                if (d.IsMonster)
                {
                    if (TryEnumOrBlank(Get(row, "Tribe"), out Tribe tribe, where, "Tribe", warnings))
                        d.Tribe = tribe;
                    else if (string.IsNullOrWhiteSpace(Get(row, "Tribe")))
                        d.Tribe = Tribe.None;
                    List<EquipSlot> slots = EnumList<EquipSlot>(Get(row, "Slots"), where, "Slots", warnings);
                    if (slots != null)
                        d.Slots = slots;
                }
                else
                {
                    d.Durability = Int(row, "Durability", d.Durability, where, warnings);
                    List<EquipSlot> slot = EnumList<EquipSlot>(Get(row, "Slots"), where, "Slots", warnings);
                    if (slot != null && slot.Count == 1)
                        d.Slot = slot[0];
                    else if (slot != null)
                        warnings.Add($"{where}: Equipment needs exactly one slot in Slots.");
                }
            }
            foreach (CardDef d in CardDb.All)
                if (!seen.Contains(d.Id))
                    warnings.Add($"Cards: '{d.Id}' is missing from the CSV; it keeps the values from code.");
            return warnings;
        }

        public static List<string> ApplyTamers(string csv)
        {
            CardDb.EnsureLoaded();
            var warnings = new List<string>();
            foreach (Dictionary<string, string> row in Rows(csv, warnings, "Tamers"))
            {
                string id = Get(row, "ID");
                if (string.IsNullOrEmpty(id))
                    continue;
                TamerDef t = CardDb.Tamer(id);
                if (t == null)
                {
                    warnings.Add($"Tamers: '{id}' has no definition in code; row ignored.");
                    continue;
                }
                string where = "Tamers " + id;
                string name = Get(row, "Name");
                if (!string.IsNullOrEmpty(name))
                    t.Name = name;
                t.Text = Get(row, "Description") ?? "";
                t.Health = Int(row, "Health", t.Health, where, warnings);
                if (t.Skill != null)
                {
                    string skillName = Get(row, "SkillName");
                    if (!string.IsNullOrEmpty(skillName))
                        t.Skill.Name = skillName;
                    t.Skill.Text = Get(row, "SkillDescription") ?? "";
                    t.Skill.Cost = Int(row, "SkillCost", t.Skill.Cost, where, warnings);
                }
            }
            return warnings;
        }

        // ---- CSV reading -------------------------------------------------------------------------

        // RFC 4180 style: comma separated, fields may be quoted, "" is a quote inside a quoted field,
        // quoted fields may span lines. A leading byte order mark is ignored.
        public static List<List<string>> Parse(string csv)
        {
            var rows = new List<List<string>>();
            if (string.IsNullOrEmpty(csv))
                return rows;
            int i = csv[0] == '﻿' ? 1 : 0;
            var row = new List<string>();
            var field = new StringBuilder();
            bool quoted = false;
            bool any = false;
            for (; i < csv.Length; i++)
            {
                char ch = csv[i];
                if (quoted)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < csv.Length && csv[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        field.Append(ch);
                    }
                    continue;
                }
                switch (ch)
                {
                    case '"':
                        quoted = true;
                        any = true;
                        break;
                    case ',':
                        row.Add(field.ToString());
                        field.Clear();
                        any = true;
                        break;
                    case '\r':
                        break;
                    case '\n':
                        row.Add(field.ToString());
                        field.Clear();
                        if (any || row.Count > 1 || row[0].Length > 0)
                            rows.Add(row);
                        row = new List<string>();
                        any = false;
                        break;
                    default:
                        field.Append(ch);
                        any = true;
                        break;
                }
            }
            if (any || field.Length > 0)
            {
                row.Add(field.ToString());
                rows.Add(row);
            }
            return rows;
        }

        private static IEnumerable<Dictionary<string, string>> Rows(string csv, List<string> warnings, string table)
        {
            List<List<string>> rows = Parse(csv);
            if (rows.Count == 0)
            {
                warnings.Add($"{table}: the CSV is empty.");
                yield break;
            }
            List<string> header = rows[0];
            for (int r = 1; r < rows.Count; r++)
            {
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int c = 0; c < header.Count; c++)
                    dict[header[c].Trim()] = c < rows[r].Count ? rows[r][c].Trim() : "";
                yield return dict;
            }
        }

        private static string Get(Dictionary<string, string> row, string column) =>
            row.TryGetValue(column, out string v) ? v : null;

        private static int Int(Dictionary<string, string> row, string column, int fallback, string where, List<string> warnings)
        {
            string s = Get(row, column);
            if (string.IsNullOrEmpty(s))
                return s == null ? fallback : 0;
            if (int.TryParse(s, out int v))
                return v;
            warnings.Add($"{where}: {column} '{s}' isn't a number.");
            return fallback;
        }

        private static bool Bool(Dictionary<string, string> row, string column, bool fallback, string where, List<string> warnings)
        {
            string s = Get(row, column);
            if (string.IsNullOrEmpty(s))
                return fallback;
            if (bool.TryParse(s, out bool v))
                return v;
            warnings.Add($"{where}: {column} '{s}' should be true or false.");
            return fallback;
        }

        private static bool TryEnum<T>(string s, out T value) where T : struct =>
            Enum.TryParse(s?.Trim(), true, out value) && Enum.IsDefined(typeof(T), value);

        private static bool TryEnumOrBlank<T>(string s, out T value, string where, string column, List<string> warnings)
            where T : struct
        {
            value = default;
            if (string.IsNullOrWhiteSpace(s))
                return false;
            if (TryEnum(s, out value))
                return true;
            warnings.Add($"{where}: unknown {column} '{s}'.");
            return false;
        }

        // Space-separated enum names. Returns null if the column is absent.
        private static List<T> EnumList<T>(string s, string where, string column, List<string> warnings) where T : struct
        {
            if (s == null)
                return null;
            var list = new List<T>();
            foreach (string part in s.Split(new[] { ' ', ';', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (TryEnum(part, out T v))
                {
                    if (!list.Contains(v))
                        list.Add(v);
                }
                else
                {
                    warnings.Add($"{where}: unknown {column} '{part}'.");
                }
            }
            return list;
        }
    }
}
