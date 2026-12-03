using System;
using UnityEngine;

namespace Lab40
{
    public sealed partial class LabSession
    {
        private enum LabPanel { None, Instructions, Materials, Controls }
        private LabPanel panel;
        private LabPanel menuHelpPanel;

        private static readonly Color Dark = new Color32(9, 17, 30, 246);
        private static readonly Color Surface = new Color32(27, 43, 62, 255);
        private GUIStyle hud, hudHeading, hudCentered, hudMuted, hudKey, hudSection, panelButton, panelPrimaryButton, readingValue;
        private float hudScale;

        private int Ui(float size) => Mathf.Max(1, Mathf.RoundToInt(size * hudScale));

        private int DisplayTemperature => (int)Math.Floor(thermostat.Temperature + 0.5);
        private string AmpUnit => microamps ? "мкА" : "мА";
        private string VoltUnit => millivolts ? "мВ" : "В";

        private void TogglePanel(LabPanel target) => SetPanel(panel == target ? LabPanel.None : target);

        private void SetPanel(LabPanel target)
        {
            if (panel != target) referenceScroll = Vector2.zero;
            panel = target;
            hover = dragging = null;
            if (target == LabPanel.Controls) controlsScroll = Vector2.zero;
            if (InTutorial)
            {
                tutorialOpenedControls |= target == LabPanel.Controls;
                tutorialOpenedMemo |= target == LabPanel.Instructions;
                tutorialOpenedMaterials |= target == LabPanel.Materials;
            }
            SetPointer(!menu && target == LabPanel.None);
        }

        private static string SocketName(BenchControl control)
        {
            switch (control.node)
            {
                case Node.R1Left: return "R1 · контакт 1 · вход тока";
                case Node.CommonRail: return "R1 · контакт 2 · возврат тока";
                case Node.SenseLeft: return "R1 · контакт 3 · потенциал +";
                case Node.SenseRight: return "R1 · контакт 4 · потенциал −";
                default: return control.name;
            }
        }

        private (string Title, string Action) HoverHint()
        {
            if (boardHovered) return ("Таблица материалов", "ЛКМ — открыть таблицу");
            BenchControl control = dragging != null ? dragging : hover;
            if (control == null)
                return wiring.Selected == null ? default : ($"Выбрано гнездо «{SocketName(wiring.Selected)}»", "ЛКМ по второму гнезду");
            switch (control.kind)
            {
                case ControlKind.Socket:
                    return SocketHint(control);
                case ControlKind.GeneratorPower: return ($"Сеть ГН3 · {(generatorOn ? "включён" : "выключен")}", "ЛКМ — переключить питание");
                case ControlKind.MeterPower: return ($"Сеть АВ1 · {(meterOn ? "включён" : "выключен")}", "ЛКМ — переключить питание");
                case ControlKind.Mode: return ($"Режим ГН3 · {(currentMode ? "ГТ (ток)" : "ИН (напряжение)")}", "ЛКМ — сменить режим");
                case ControlKind.GeneratorKnob:
                    return (currentMode ? $"Уставка тока · {drive * 20:0.00} мА" : $"Уставка напряжения · {drive * 10:0.00} В",
                        "Колесо или перетаскивание ЛКМ · Shift — точная регулировка");
                case ControlKind.TemperatureKnob: return ($"Терморегулятор · {settingK:0} К", "Колесо или перетаскивание ЛКМ");
                case ControlKind.Fan: return ($"Обдув · {(fanOn ? "включён" : "выключен")}", "ЛКМ — переключить обдув");
                case ControlKind.AmpRange: return ($"Предел амперметра · {AmpRanges[ampScale]} {AmpUnit}", "ЛКМ или колесо — выбрать предел");
                case ControlKind.VoltRange: return ($"Предел вольтметра · {VoltRanges[voltScale]} {VoltUnit}", "ЛКМ или колесо — выбрать предел");
                case ControlKind.AmpUnits: return ($"Единицы амперметра · {AmpUnit}", "ЛКМ — сменить единицы");
                case ControlKind.VoltUnits: return ($"Единицы вольтметра · {VoltUnit}", "ЛКМ — сменить единицы");
                case ControlKind.HintOnly: return (control.name, "Вне схемы опыта № 40");
                default: return (control.name, null);
            }
        }

        private (string, string) SocketHint(BenchControl socket)
        {
            BenchControl first = wiring.Selected;
            BenchControl partner = wiring.ConnectedSocket(socket);
            if (first == null)
                return (SocketName(socket), partner == null ? "ЛКМ — начать соединение" :
                    "Гнездо занято. Для снятия провода выберите оба его конца.");
            if (partner == first)
                return ($"{SocketName(first)} → {SocketName(socket)}", "ЛКМ — снять провод");
            if (first.node == socket.node)
                return (SocketName(socket), "Выберите гнездо другого контакта");
            if (partner != null || wiring.ConnectedSocket(first) != null)
                return (SocketName(socket), "Гнездо занято. Сначала снимите провод");
            return ($"{SocketName(first)} → {SocketName(socket)}", "ЛКМ — подключить провод");
        }

        private void InterfaceStyles()
        {
            float scale = Mathf.Clamp(Screen.height / 900f, 0.86f, 3f);
            if (hud != null && hudScale == scale) return;
            hudScale = scale;
            hud = InterfaceText(Ui(18), MenuInk, wrap: true);
            hudHeading = InterfaceText(Ui(25), MenuInk, bold: true, wrap: true);
            hudCentered = InterfaceText(Ui(18), MenuInk, alignment: TextAnchor.MiddleCenter, wrap: true);
            hudMuted = InterfaceText(Ui(16), MenuMuted, wrap: true);
            hudKey = InterfaceText(Ui(16), MenuAccent, bold: true, alignment: TextAnchor.MiddleCenter, wrap: true);
            hudSection = InterfaceText(Ui(19), MenuInk, bold: true, wrap: true);
            panelButton = InterfaceText(Ui(17), MenuInk, bold: true, alignment: TextAnchor.MiddleCenter, wrap: true);
            panelPrimaryButton = InterfaceText(Ui(17), MenuBackground, bold: true, alignment: TextAnchor.MiddleCenter, wrap: true);
            readingValue = InterfaceText(Ui(20), MenuAccent, bold: true, alignment: TextAnchor.MiddleRight);
        }

        private GUIStyle InterfaceText(int size, Color color, bool bold = false,
                                       TextAnchor alignment = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var style = new GUIStyle
            {
                font = bold ? interfaceBoldFont : interfaceFont,
                fontSize = size,
                alignment = alignment,
                wordWrap = wrap,
                clipping = TextClipping.Clip
            };
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            return style;
        }

        private void DrawSurface(Rect rect)
        {
            Fill(rect, MenuBorder);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), MenuSurface);
            Fill(new Rect(rect.x, rect.y, rect.width, Ui(2)), MenuAccent);
        }

        private bool PanelButton(Rect rect, string label, bool primary = false)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            if (primary)
            {
                Fill(rect, hover ? MenuAccentHover : MenuAccent);
                return GUI.Button(rect, label, panelPrimaryButton);
            }
            Fill(rect, hover ? MenuAccent : MenuBorder);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), hover ? MenuBorder : Surface);
            return GUI.Button(rect, label, panelButton);
        }

        private void DrawWorkspace()
        {
            int margin = Ui(12), inset = Ui(14);
            float availableWidth = Screen.width - 2 * margin;
            const string shortcuts = "[I] Управление   [Tab / H] Памятка   [M] Таблица   [O] Настройки   [ПКМ] Лупа   [Esc] Меню";
            string installation = InTutorial ? "Учебная установка" : $"Установка № {installationNumber}";
            string circuitStatus = circuitReady ? "схема собрана" :
                wiring.Electrical.Count == 0 ? "схема разомкнута" : $"провода: {wiring.Electrical.Count} · сверить по Tab";
            string source = generatorOn ? (currentMode ? "ГТ" : "ИН") : "ГН3 выкл.";
            string instruments = meterOn
                ? $"I {DisplayReading(ampsText, AmpUnit)}   U {DisplayReading(voltsText, VoltUnit)}"
                : "АВ1 выкл.";
            string status = $"{installation}   |   {circuitStatus}   |   {source}   |   T {DisplayTemperature} → {settingK:0} К   |   {instruments}";
            GUIContent shortcutContent = new GUIContent(shortcuts);
            GUIContent statusContent = new GUIContent(status);
            float naturalWidth = Mathf.Max(hudMuted.CalcSize(shortcutContent).x, hud.CalcSize(statusContent).x);
            float width = Mathf.Min(Mathf.Round(Screen.width * 0.73f), Mathf.Ceil(naturalWidth) + 2 * inset);
            float textWidth = width - 2 * inset;
            float shortcutHeight = Mathf.Max(Ui(30), Mathf.Ceil(hudMuted.CalcHeight(shortcutContent, textWidth)) + Ui(8));
            float statusHeight = Mathf.Max(Ui(34), Mathf.Ceil(hud.CalcHeight(statusContent, textWidth)) + Ui(10));
            Rect bar = new Rect(margin, margin, width, shortcutHeight + statusHeight + 1);
            workspaceBarRight = bar.xMax;
            workspacePanelTop = bar.yMax + margin;
            Fill(bar, Dark);
            GUI.Label(new Rect(bar.x + inset, bar.y, textWidth, shortcutHeight), shortcutContent, hudMuted);
            Fill(new Rect(bar.x + inset, bar.y + shortcutHeight, textWidth, 1), MenuBorder);
            GUI.Label(new Rect(bar.x + inset, bar.y + shortcutHeight + 1, textWidth, statusHeight), statusContent, hud);

            if (panel != LabPanel.None) return;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                float promptWidth = Mathf.Min(availableWidth, Ui(440));
                Rect prompt = new Rect(Mathf.Round((Screen.width - promptWidth) / 2), Mathf.Round(Screen.height * 0.55f), promptWidth, Ui(40));
                DrawSurface(prompt);
                GUI.Label(prompt, "Щёлкните, чтобы управлять камерой", hudCentered);
                return;
            }
            MarkSelection();
            float tutorialTop = workspacePanelTop;
            if (hover != null && (hover.kind == ControlKind.GeneratorPower || hover.kind == ControlKind.MeterPower))
                tutorialTop = DrawInstrumentReadings(workspacePanelTop) + margin;
            if (InTutorial)
            {
                MarkTutorialSocket();
                DrawTutorial(tutorialTop);
            }
            float x = Mathf.Round(Screen.width * 0.5f), y = Mathf.Round(Screen.height * 0.5f);
            int radius = Ui(4), dot = Ui(2);
            Fill(new Rect(x - radius, y - radius, 2 * radius, 2 * radius), Dark);
            Fill(new Rect(x - dot, y - dot, 2 * dot, 2 * dot), hover != null || boardHovered ? MenuAccent : MenuInk);
            DrawHoverHint(x, y, availableWidth);
        }

        private void DrawHoverHint(float x, float y, float availableWidth)
        {
            var hint = HoverHint();
            if (string.IsNullOrEmpty(hint.Title)) return;
            int inset = Ui(15), padding = Ui(9), gap = Ui(3);
            var title = new GUIContent(hint.Title);
            var action = new GUIContent(hint.Action ?? string.Empty);
            float naturalWidth = Mathf.Ceil(Mathf.Max(hudSection.CalcSize(title).x, hudMuted.CalcSize(action).x));
            float width = Mathf.Min(availableWidth, Ui(530), naturalWidth + 2 * inset);
            float textWidth = width - 2 * inset;
            float titleHeight = Mathf.Ceil(hudSection.CalcHeight(title, textWidth));
            float actionHeight = action.text.Length > 0 ? gap + Mathf.Ceil(hudMuted.CalcHeight(action, textWidth)) : 0;
            float height = titleHeight + actionHeight + 2 * padding;
            float top = y + Ui(25);
            if (top + height > Screen.height - padding) top = Mathf.Max(padding, y - Ui(25) - height);
            var rect = new Rect(Mathf.Round(x - width / 2), Mathf.Round(top), width, height);
            DrawSurface(rect);
            GUI.Label(new Rect(rect.x + inset, rect.y + padding, textWidth, titleHeight), title, hudSection);
            if (actionHeight > 0)
                GUI.Label(new Rect(rect.x + inset, rect.y + padding + titleHeight + gap, textWidth, actionHeight - gap), action, hudMuted);
        }

        private static string DisplayReading(string reading, string units) => reading == "OL" ? reading : reading.Replace('.', ',') + " " + units;

        private float DrawInstrumentReadings(float lowerTop)
        {
            int margin = Ui(12), inset = Ui(16), row = Ui(34), header = Ui(43);
            float width = Mathf.Min(Ui(350), Screen.width - 2 * margin);
            float x = Screen.width - width - margin;
            float top = x < workspaceBarRight + margin ? lowerTop : margin;
            Rect window = new Rect(x, top, width, header + 4 * row + inset);
            DrawSurface(window);
            GUI.Label(new Rect(x + inset, top + Ui(3), width - 2 * inset, header), "Показания приборов", hudSection);
            Rect line = new Rect(x + inset, top + header, width - 2 * inset, row);
            string source = generatorOn ? (currentMode ? $"{drive * 20:0.00} мА · ГТ" : $"{drive * 10:0.00} В · ИН") : "Выкл.";
            DrawReading(line, "Уставка ГН3", source);
            line.y += row;
            DrawReading(line, "Ток АВ1", meterOn ? DisplayReading(ampsText, AmpUnit) : "Выкл.");
            line.y += row;
            DrawReading(line, "Напряжение АВ1", meterOn ? DisplayReading(voltsText, VoltUnit) : "Выкл.");
            line.y += row;
            DrawReading(line, "Температура", $"{DisplayTemperature} К");
            return window.yMax;
        }

        private float workspaceBarRight;
        private float workspacePanelTop;

        private void DrawReading(Rect row, string label, string value)
        {
            Fill(new Rect(row.x, row.y, row.width, 1), MenuBorder);
            float valueWidth = Mathf.Min(Ui(146), row.width * 0.49f);
            GUI.Label(new Rect(row.x, row.y, row.width - valueWidth - Ui(6), row.height), label, hudMuted);
            GUI.Label(new Rect(row.xMax - valueWidth, row.y, valueWidth, row.height), value, readingValue);
        }

    }
}
