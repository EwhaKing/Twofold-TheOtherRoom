using System.Collections.Generic;
using System.Text;

/// <summary>
/// CSV 파서. 따옴표로 감싼 칸 안의 쉼표·줄바꿈, "" (따옴표 이스케이프) 지원
/// 런타임 표 읽기와 에디터 툴이 같이 씀
/// </summary>
public static class LocalizationCsv
{
    public static List<List<string>> Parse(string csv)
    {
        var rows = new List<List<string>>();
        if (string.IsNullOrEmpty(csv)) return rows;

        // 엑셀이 붙이는 BOM 제거
        if (csv[0] == '﻿') csv = csv.Substring(1);

        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;

        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];

            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < csv.Length && csv[i + 1] == '"') { cell.Append('"'); i++; }
                    else quoted = false;
                }
                else if (c != '\r')
                {
                    cell.Append(c);
                }
                continue;
            }

            switch (c)
            {
                case '"':
                    quoted = true;
                    break;
                case ',':
                    row.Add(cell.ToString());
                    cell.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    row.Add(cell.ToString());
                    cell.Clear();
                    rows.Add(row);
                    row = new List<string>();
                    break;
                default:
                    cell.Append(c);
                    break;
            }
        }

        if (cell.Length > 0 || row.Count > 0)
        {
            row.Add(cell.ToString());
            rows.Add(row);
        }
        return rows;
    }
}
