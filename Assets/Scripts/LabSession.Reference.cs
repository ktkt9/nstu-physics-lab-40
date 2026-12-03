using System.Globalization;
using UnityEngine;

namespace Lab40
{
    public sealed partial class LabSession
    {
        private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
        private static readonly (string Name, double Gap)[] ReferenceMaterials =
        {
            ("Ge", 0.72), ("Si", 1.12), ("InSb", 0.17), ("GaAs", 1.42),
            ("GaP", 2.26), ("CdS", 2.42), ("CdSe", 1.70), ("PbS", 0.41)
        };
        private static readonly (string From, string To)[] Connections =
        {
            ("ГН3 +", "АВ1 I"),
            ("АВ1 * (амперметр)", "R1 · контакт 1 (левый токовый)"),
            ("R1 · контакт 2 (правая общая шина)", "ГН3 −"),
            ("АВ1 U", "R1 · контакт 3 (верхний левый)"),
            ("АВ1 * (вольтметр)", "R1 · контакт 4 (верхний правый)")
        };

        private Vector2 referenceScroll;

        private void OpenReferencePanel(LabPanel target)
        {
            if (menu)
            {
                menuHelpPanel = target;
                referenceScroll = Vector2.zero;
                if (target == LabPanel.Controls) controlsScroll = Vector2.zero;
            }
            else SetPanel(target);
        }

        private void DrawPanel(LabPanel currentPanel)
        {
            if (currentPanel == LabPanel.Controls)
            {
                DrawControls();
                return;
            }

            bool materials = currentPanel == LabPanel.Materials;
            bool memo = !menu && !materials;
            bool hasFooter = !materials || menu;
            int margin = Ui(12), padding = Ui(16), gap = Ui(8);
            float width = Mathf.Min(Screen.width - 2 * margin, Ui(materials ? 630 : memo ? 700 : 880));
            float innerWidth = width - 2 * padding;
            float x = memo ? margin : Mathf.Round((Screen.width - width) / 2);
            float closeWidth = Ui(104), buttonHeight = Ui(42);
            string title = materials ? "Таблица материалов" : memo ? "Памятка по работе № 40" : "Справка по работе № 40";
            var titleContent = new GUIContent(title);
            float titleWidth = innerWidth - closeWidth - gap;
            float header = Mathf.Max(buttonHeight, Mathf.Ceil(hudHeading.CalcHeight(titleContent, titleWidth))) + padding + gap;
            float footer = hasFooter ? buttonHeight + gap + padding : padding;

            GUIStyle scrollbar = GUI.skin.verticalScrollbar;
            float gutter = Mathf.Max(Ui(19), scrollbar.fixedWidth + scrollbar.margin.left + scrollbar.margin.right);
            float contentWidth = innerWidth - gutter;
            float contentHeight = DrawReferenceContent(contentWidth, materials, memo, false);
            float top = memo ? Mathf.Min(workspacePanelTop, Mathf.Round(Screen.height * 0.4f)) : margin;
            float bodyHeight = Mathf.Max(1f, Mathf.Min(contentHeight, Screen.height - top - margin - header - footer));
            float height = header + bodyHeight + footer;
            if (!memo)
            {
                top = Mathf.Round((Screen.height - height) / 2);
                Fill(new Rect(0, 0, Screen.width, Screen.height), new Color32(7, 13, 24, 178));
            }

            var window = new Rect(x, top, width, height);
            DrawSurface(window);
            float left = x + padding;
            GUI.Label(new Rect(left, top + padding, titleWidth, header - padding - gap), titleContent, hudHeading);
            if (PanelButton(new Rect(window.xMax - padding - closeWidth, top + padding, closeWidth, buttonHeight), "Закрыть"))
            {
                if (menu) BackMenuPage();
                else SetPanel(LabPanel.None);
                return;
            }

            var viewport = new Rect(left, top + header, innerWidth, bodyHeight);
            referenceScroll = GUI.BeginScrollView(viewport, referenceScroll, new Rect(0, 0, contentWidth, contentHeight));
            DrawReferenceContent(contentWidth, materials, memo, true);
            GUI.EndScrollView();

            if (!hasFooter) return;
            float y = viewport.yMax + gap;
            if (materials)
            {
                if (PanelButton(new Rect(left, y, Ui(134), buttonHeight), "← К справке"))
                    OpenReferencePanel(LabPanel.Instructions);
                return;
            }

            int buttons = menu ? 3 : 2;
            float buttonWidth = Mathf.Floor((innerWidth - (buttons - 1) * gap) / buttons);
            string pdf = buttonWidth >= Ui(195) ? "Открыть PDF (ЛР № 40)" : "Открыть PDF";
            string table = buttonWidth >= Ui(164) ? "Таблица материалов" : "Материалы";
            if (PanelButton(new Rect(left, y, buttonWidth, buttonHeight), pdf)) OpenMethodPdf();
            if (PanelButton(new Rect(left + buttonWidth + gap, y, buttonWidth, buttonHeight), table))
                OpenReferencePanel(LabPanel.Materials);
            if (menu && PanelButton(new Rect(left + 2 * (buttonWidth + gap), y, buttonWidth, buttonHeight), "Управление"))
                OpenReferencePanel(LabPanel.Controls);
        }

        private float DrawReferenceContent(float width, bool materials, bool memo, bool draw)
        {
            if (materials) return DrawMaterialRows(width, draw);

            float y = 0;
            ReferenceLine(ref y, width, "1. Соберите измерительную цепь", hudSection, draw);
            ReferenceLine(ref y, width, "Выберите ЛКМ первое гнездо, затем второе. Чтобы снять провод, повторите щелчки по его концам.", hud, draw);
            int inset = Ui(10), arrowWidth = Ui(26);
            float columnWidth = Mathf.Floor((width - arrowWidth) / 2);
            float textWidth = columnWidth - 2 * inset;
            int header = Ui(27);
            if (draw)
            {
                GUI.Label(new Rect(inset, y, textWidth, header), "Откуда", hudMuted);
                GUI.Label(new Rect(columnWidth + arrowWidth + inset, y, textWidth, header), "Куда", hudMuted);
            }
            y += header;
            foreach (var connection in Connections)
            {
                var from = new GUIContent(connection.From);
                var to = new GUIContent(connection.To);
                float textHeight = Mathf.Max(hud.CalcHeight(from, textWidth), hud.CalcHeight(to, textWidth));
                float row = Mathf.Max(Ui(34), Mathf.Ceil(textHeight) + Ui(10));
                if (draw)
                {
                    Fill(new Rect(0, y, width, row), Surface);
                    GUI.Label(new Rect(inset, y, textWidth, row), from, hud);
                    GUI.Label(new Rect(columnWidth, y, arrowWidth, row), "→", hudKey);
                    GUI.Label(new Rect(columnWidth + arrowWidth + inset, y, textWidth, row), to, hud);
                }
                y += row + Ui(3);
            }

            y += Ui(12);
            ReferenceLine(ref y, width, "2. Включите приборы и задайте ток", hudSection, draw);
            ReferenceLine(ref y, width,
                "Включите «Сеть» на ГН3 и АВ1. Выберите режим ГТ и установите заданный ток от 1 до 3 мА. " +
                "Начальные пределы АВ1 — 20 мА и 2 В. При OL увеличьте предел. При малом напряжении переключите вольтметр на мВ.", hud, draw);
            y += Ui(8);
            ReferenceLine(ref y, width, "3. Снимите показания при нагреве", hudSection, draw);
            ReferenceLine(ref y, width,
                "Запишите T, I и U при 290 К до нагрева. Затем снимайте показания через каждые 10 К до 390 К. " +
                "Во время нагрева вентилятор выключен. Записывайте показания в отчёт.", hud, draw);
            if (!memo)
            {
                y += Ui(8);
                ReferenceLine(ref y, width,
                    "Backspace отменяет выбор гнезда. Клавиши 1, 2, 3 приближают АВ1, термостат и ГН3. Home возвращает общий вид.", hudMuted, draw);
                ReferenceLine(ref y, width, "Нагрев и охлаждение идут в реальном времени, в том числе при открытой справке.", hudMuted, draw);
            }
            return y;
        }

        private void ReferenceLine(ref float y, float width, string text, GUIStyle style, bool draw)
        {
            var content = new GUIContent(text);
            float height = Mathf.Ceil(style.CalcHeight(content, width)) + Ui(5);
            if (draw) GUI.Label(new Rect(0, y, width, height), content, style);
            y += height + Ui(3);
        }

        private float DrawMaterialRows(float width, bool draw)
        {
            float y = 0;
            ReferenceLine(ref y, width, "Сопоставьте полученное ΔE с ближайшим справочным значением.", hud, draw);
            y += Ui(6);
            int row = Ui(37), inset = Ui(12);
            if (!draw) return y + row * (ReferenceMaterials.Length + 1);

            for (int i = 0; i <= ReferenceMaterials.Length; ++i)
            {
                bool header = i == 0;
                Fill(new Rect(0, y, width, row - 1), header ? MenuBorder : i % 2 == 0 ? Surface : MenuBackground);
                GUI.Label(new Rect(inset, y, width / 2 - inset, row),
                    header ? "Материал" : ReferenceMaterials[i - 1].Name, hudSection);
                GUI.Label(new Rect(width / 2, y, width / 2 - inset, row),
                    header ? "ΔE, эВ" : ReferenceMaterials[i - 1].Gap.ToString("0.00", Russian), readingValue);
                y += row;
            }
            return y;
        }
    }
}
