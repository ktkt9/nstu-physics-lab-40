using UnityEngine;

namespace Lab40
{
    public sealed partial class LabSession
    {
        private static readonly (string Key, string Action)[] Hotkeys =
        {
            ("Мышь", "Поверните камеру."),
            ("WASD / стрелки", "Перемещайтесь вокруг стола."),
            ("+ / −", "Поднимите или опустите камеру."),
            ("1 / Num 1", "Перейдите к амперметру и вольтметру АВ1."),
            ("2 / Num 2", "Перейдите к термостату."),
            ("3 / Num 3", "Перейдите к генератору ГН3."),
            ("Home", "Вернитесь к общему виду стола."),
            ("ПКМ", "Удерживайте для приближения."),
            ("ПКМ + колесо", "Измените кратность лупы."),
            ("ЛКМ по кнопке", "Переключите питание, режим, предел или единицы."),
            ("ЛКМ по гнёздам", "Щёлкните по двум гнёздам, чтобы подключить или снять провод."),
            ("ЛКМ / колесо", "Потяните ручку мышью или поверните её колесом."),
            ("Shift", "Удерживайте для точной регулировки ручки."),
            ("Backspace", "Отмените выбор первого гнезда."),
            ("R", "Отсоедините все провода."),
            ("I", "Откройте или закройте окно управления."),
            ("Tab / H", "Откройте или закройте памятку."),
            ("M", "Откройте или закройте таблицу материалов."),
            ("O", "Откройте настройки камеры."),
            ("Esc", "Закройте окно или откройте меню."),
            ("Enter", "Перейдите к следующему шагу обучения."),
            ("B", "Вернитесь к предыдущему шагу обучения.")
        };

        private Vector2 controlsScroll;

        private void DrawControls()
        {
            int margin = Ui(12), inset = Ui(16);
            float width = Mathf.Min(Ui(940), Screen.width - 2 * margin);
            float top = menu ? margin : Mathf.Min(workspacePanelTop, Mathf.Round(Screen.height * 0.4f));
            float x = menu ? Mathf.Round((Screen.width - width) / 2) : margin;
            int columns = width >= Ui(790) ? 2 : 1;
            int rows = (Hotkeys.Length + columns - 1) / columns;
            GUIStyle scrollbar = GUI.skin.verticalScrollbar;
            float gutter = Mathf.Max(Ui(19), scrollbar.fixedWidth + scrollbar.margin.left + scrollbar.margin.right);
            float contentWidth = width - 2 * inset - gutter;
            float gap = columns == 2 ? Ui(8) : 0;
            float columnWidth = (contentWidth - gap) / columns;
            float keyWidth = Mathf.Min(Ui(146), Mathf.Round(columnWidth * 0.39f));
            int rowGap = Ui(4);
            float actionWidth = columnWidth - keyWidth - Ui(20);
            int rowHeight = Ui(46);
            for (int i = 0; i < Hotkeys.Length; ++i)
                rowHeight = Mathf.Max(rowHeight, Ui(8) + Mathf.Max(
                    Mathf.CeilToInt(hud.CalcHeight(new GUIContent(Hotkeys[i].Action), actionWidth)),
                    Mathf.CeilToInt(hudKey.CalcHeight(new GUIContent(Hotkeys[i].Key), keyWidth - Ui(12)))));

            float contentHeight = rows * (rowHeight + rowGap) - rowGap;
            int closeWidth = Ui(123);
            var title = new GUIContent("Управление и горячие клавиши");
            float titleWidth = width - closeWidth - 3 * inset;
            float headerHeight = Mathf.Max(Ui(66), Mathf.Ceil(hudHeading.CalcHeight(title, titleWidth)) + Ui(20));
            float visibleHeight = Mathf.Max(Ui(30), Mathf.Min(contentHeight, Screen.height - top - headerHeight - 2 * margin));
            DrawSurface(new Rect(x, top, width, headerHeight + visibleHeight + margin));
            GUI.Label(new Rect(x + inset, top + Ui(4), titleWidth, headerHeight - Ui(8)), title, hudHeading);
            string close = menu ? "К справке" : "Закрыть [I]";
            if (PanelButton(new Rect(x + width - closeWidth - inset, top + Ui(12), closeWidth, Ui(40)), close))
            {
                if (menu) OpenReferencePanel(LabPanel.Instructions);
                else SetPanel(LabPanel.None);
                return;
            }

            Rect viewport = new Rect(x + inset, top + headerHeight, width - 2 * inset, visibleHeight);
            controlsScroll = GUI.BeginScrollView(viewport, controlsScroll, new Rect(0, 0, contentWidth, contentHeight));
            for (int i = 0; i < Hotkeys.Length; ++i)
            {
                var entry = Hotkeys[i];
                float left = Mathf.Round((i / rows) * (columnWidth + gap));
                float y = (i % rows) * (rowHeight + rowGap);
                Fill(new Rect(left, y, columnWidth, rowHeight), i % 2 == 0 ? Dark : MenuBackground);
                Fill(new Rect(left + Ui(4), y + Ui(4), keyWidth, rowHeight - Ui(8)), Surface);
                GUI.Label(new Rect(left + Ui(10), y, keyWidth - Ui(12), rowHeight), entry.Key, hudKey);
                GUI.Label(new Rect(left + keyWidth + Ui(12), y, actionWidth, rowHeight), entry.Action, hud);
            }
            GUI.EndScrollView();
        }
    }
}
