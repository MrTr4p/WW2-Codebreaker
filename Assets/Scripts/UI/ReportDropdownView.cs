using System;
using UnityEngine;

namespace Codebreaker
{
    public partial class CodebreakerGame
    {
        private int reportDropdown = -1, reportDropdownChoice, reportDropdownTop;
        private Rect reportDropdownAnchor;
        private string[] reportDropdownChoices;
        private Action<string> reportDropdownSelect;
        private bool reportDropdownPaper;
        private const float ReportOptionHeight = 38;

        private void CloseReportDropdown()
        { reportDropdown = -1; reportDropdownChoices = null; reportDropdownSelect = null; }

        private int ReportVisibleRows => Math.Min(6, reportDropdownChoices?.Length ?? 0);
        private Rect ReportDropdownMenu => new Rect(reportDropdownAnchor.x,
            Math.Min(reportDropdownAnchor.yMax + 4, 810 - ReportVisibleRows * ReportOptionHeight),
            reportDropdownAnchor.width, ReportVisibleRows * ReportOptionHeight);

        private void SelectReportDropdown(int index)
        {
            var select = reportDropdownSelect;
            string value = reportDropdownChoices[index];
            CloseReportDropdown();
            select(value);
            assessment = "";
        }

        private bool HandleReportDropdownKeys(Event e)
        {
            if (reportDropdown < 0 || e.type != EventType.KeyDown) return false;
            switch (e.keyCode)
            {
                case KeyCode.Escape: CloseReportDropdown(); break;
                case KeyCode.UpArrow: reportDropdownChoice = Mathf.Max(0, reportDropdownChoice - 1); break;
                case KeyCode.DownArrow: reportDropdownChoice = Mathf.Min(reportDropdownChoices.Length - 1, reportDropdownChoice + 1); break;
                case KeyCode.Home: reportDropdownChoice = 0; break;
                case KeyCode.End: reportDropdownChoice = reportDropdownChoices.Length - 1; break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter: SelectReportDropdown(reportDropdownChoice); break;
                default: return false;
            }
            reportDropdownTop = Mathf.Clamp(reportDropdownChoice - ReportVisibleRows + 1, 0, Math.Max(0, (reportDropdownChoices?.Length ?? 0) - ReportVisibleRows));
            e.Use();
            return true;
        }

        // Handle the open menu before drawing any controls beneath it.
        private void HandleReportDropdownPointer()
        {
            var e = Event.current;
            if (reportDropdown < 0) return;
            if (e.type == EventType.ScrollWheel && ReportDropdownMenu.Contains(e.mousePosition))
            { reportDropdownTop = Mathf.Clamp(reportDropdownTop + (e.delta.y > 0 ? 1 : -1), 0, reportDropdownChoices.Length - ReportVisibleRows); e.Use(); return; }
            if (e.type != EventType.MouseDown || e.button != 0) return;
            if (ReportDropdownMenu.Contains(e.mousePosition))
            {
                int index = Mathf.FloorToInt((e.mousePosition.y - ReportDropdownMenu.y) / ReportOptionHeight);
                SelectReportDropdown(index + reportDropdownTop);
                e.Use();
            }
            else if (!reportDropdownAnchor.Contains(e.mousePosition))
            { CloseReportDropdown(); e.Use(); }
        }

        private void DrawReportDropdown(int id, Rect rect, string label, string value,
            string[] choices, Action<string> select, bool paper = true)
        {
            Color ink = paper ? DeskInk : Phosphor;
            Color border = paper ? FieldUI.Hex("95835D") : DimPhosphor;
            ui.Text(new Rect(rect.x, rect.y - 30, rect.width, 24), label, paper ? 15 : 12, ink, ui.Mono);
            bool hover = rect.Contains(Event.current.mousePosition);
            FieldUI.Fill(rect, paper ? FieldUI.Hex(hover ? "F1E5C7" : "ECDFBE") : FieldUI.Panel);
            FieldUI.Border(rect, border);
            string caption = string.IsNullOrEmpty(value) ? "Select " + label.ToLowerInvariant() : value;
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                if (reportDropdown == id) CloseReportDropdown();
                else
                {
                    reportDropdown = id; reportDropdownAnchor = rect; reportDropdownChoices = choices;
                    reportDropdownSelect = select; reportDropdownPaper = paper;
                    reportDropdownChoice = Mathf.Max(0, Array.IndexOf(choices, value));
                    reportDropdownTop = Mathf.Clamp(reportDropdownChoice - ReportVisibleRows + 1, 0, Math.Max(0, choices.Length - ReportVisibleRows));
                }
            }
            ui.Text(new Rect(rect.x + 16, rect.y, rect.width - 64, rect.height), caption,
                paper ? 23 : 17, ink, ui.Mono, false, TextAnchor.MiddleLeft);
            ui.Text(new Rect(rect.xMax - 43, rect.y, 28, rect.height), reportDropdown == id ? "▴" : "▾",
                23, ink, ui.Mono, false, TextAnchor.MiddleCenter);
        }

        private void DrawReportDropdownMenu()
        {
            if (reportDropdown < 0) return;
            Rect menu = ReportDropdownMenu;
            FieldUI.Fill(new Rect(menu.x + 5, menu.y + 5, menu.width, menu.height), new Color(0, 0, 0, .25f));
            FieldUI.Fill(menu, reportDropdownPaper ? FieldUI.Hex("F1E5C7") : FieldUI.Panel);
            for (int rowIndex = 0; rowIndex < ReportVisibleRows; rowIndex++)
            {
                int i = rowIndex + reportDropdownTop;
                Rect row = new Rect(menu.x, menu.y + rowIndex * ReportOptionHeight, menu.width, ReportOptionHeight);
                bool hover = row.Contains(Event.current.mousePosition);
                if (hover || i == reportDropdownChoice)
                    FieldUI.Fill(row, reportDropdownPaper ? FieldUI.Hex("D7C499") : FieldUI.Line);
                ui.Text(new Rect(row.x + 16, row.y, row.width - 32, row.height), reportDropdownChoices[i],
                    reportDropdownPaper ? 21 : 17, reportDropdownPaper ? DeskInk : Phosphor,
                    ui.Mono, false, TextAnchor.MiddleLeft);
            }
            FieldUI.Border(menu, reportDropdownPaper ? FieldUI.Hex("95835D") : DimPhosphor);
        }
    }
}
