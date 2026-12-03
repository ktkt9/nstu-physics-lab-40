using UnityEngine;

namespace Lab40
{
    public sealed partial class LabSession
    {
        private const float StartWidth = 1280, StartHeight = 720;
        private const string StartTitle = "Определение ширины запрещённой зоны полупроводника";
        private const string LabName = "Виртуальная физическая лабораторная работа";
        private static readonly Color StartCard = new Color32(16, 29, 46, 255);
        private static readonly Color StartButtonFill = new Color32(26, 43, 62, 255);
        private static readonly Color StartNumberFill = new Color32(24, 53, 62, 255);
        private GUIStyle startHeading, startCopy, startLabel, startNumber, startBrand;
        private GUIStyle startPrimary, startSecondary;
        private float startScale;
        private bool startCompact;
        private Vector2 startScroll;

        private int StartPixels(float value) => Mathf.Max(1, Mathf.RoundToInt(value * startScale));

        private void StartStyles(float scale, bool compact)
        {
            if (startHeading != null && startScale == scale && startCompact == compact) return;
            startScale = scale;
            startCompact = compact;
            startHeading = InterfaceText(StartPixels(compact ? 35 : 46), MenuInk, bold: true, wrap: true);
            startCopy = InterfaceText(StartPixels(compact ? 16 : 17), MenuInk, wrap: true);
            startLabel = InterfaceText(StartPixels(15), MenuMuted, bold: true);
            startNumber = InterfaceText(StartPixels(16), MenuAccent, bold: true, alignment: TextAnchor.MiddleCenter);
            startBrand = InterfaceText(StartPixels(13), StartCard, bold: true);
            startPrimary = InterfaceText(StartPixels(19), MenuBackground, bold: true,
                alignment: TextAnchor.MiddleCenter, wrap: true);
            startSecondary = InterfaceText(StartPixels(17), MenuInk, bold: true,
                alignment: TextAnchor.MiddleCenter, wrap: true);
        }

        private void DrawStartScreen(bool interactive)
        {
            Fill(new Rect(0, 0, Screen.width, Screen.height), MenuBackground);
            float scale = Mathf.Min((Screen.width - 28) / StartWidth, (Screen.height - 28) / StartHeight);
            if (scale >= 0.69f)
            {
                StartStyles(scale, false);
                DrawWideStart(interactive);
            }
            else
            {
                StartStyles(Mathf.Clamp(Screen.width / 670f, 0.84f, 1.15f), true);
                DrawCompactStart(interactive);
            }
        }

        private void DrawWideStart(bool interactive)
        {
            float x = Mathf.Round((Screen.width - StartWidth * startScale) / 2);
            float y = Mathf.Round((Screen.height - StartHeight * startScale) / 2);
            Rect Area(float left, float top, float width, float height) => Rect.MinMaxRect(
                x + Mathf.Round(left * startScale), y + Mathf.Round(top * startScale),
                x + Mathf.Round((left + width) * startScale), y + Mathf.Round((top + height) * startScale));

            Rect card = Area(0, 0, StartWidth, StartHeight);
            Fill(card, MenuBorder);
            Fill(new Rect(card.x + 1, card.y + 1, card.width - 2, card.height - 2), StartCard);
            Fill(Area(43, 40, 4, 33), MenuAccent);
            GUI.Label(Area(59, 38, 600, 37), LabName, startLabel);
            DrawStartBrand(Area(919, 27, 318, 56));
            Fill(Area(43, 103, 1194, 1), MenuBorder);

            DrawStartNumber(Area(43, 145, 130, 36));
            GUI.Label(Area(43, 194, 535, 171),
                "Определение ширины\nзапрещённой зоны\nполупроводника", startHeading);
            DrawStartActions(Area(43, 392, 529, 56), interactive);
            DrawStartCredits(Area(43, 549, 529, 127));
            DrawStartPhoto(Area(610, 135, 627, 541));
        }

        private void DrawCompactStart(bool interactive)
        {
            int margin = StartPixels(12), padding = StartPixels(16), gap = StartPixels(10);
            float width = Mathf.Min(Screen.width - 2 * margin, StartPixels(690));
            var viewport = new Rect(Mathf.Round((Screen.width - width) / 2), margin, width, Screen.height - 2 * margin);
            Fill(viewport, StartCard);
            GUIStyle scrollbar = GUI.skin.verticalScrollbar;
            float contentWidth = width - Mathf.Max(StartPixels(18), scrollbar.fixedWidth + scrollbar.margin.horizontal);
            float innerWidth = contentWidth - 2 * padding;
            float brandWidth = Mathf.Min(StartPixels(318), innerWidth);
            float brandHeight = StartPixels(55), numberHeight = StartPixels(34);
            float numberWidth = StartPixels(123);
            bool separateNumber = brandWidth + numberWidth + gap > innerWidth;
            float numberY = separateNumber ? padding + brandHeight + gap : padding;
            float titleY = separateNumber ? numberY + numberHeight + gap : padding + brandHeight + gap;
            var title = new GUIContent(StartTitle);
            float titleHeight = Mathf.Ceil(startHeading.CalcHeight(title, innerWidth)) + StartPixels(6);
            float actionY = titleY + titleHeight + gap;
            float actionHeight = StartPixels(52);
            float photoY = actionY + 2 * actionHeight + StartPixels(12) + padding;
            float photoHeight = Mathf.Round(innerWidth * 5 / 6) + StartPixels(37);
            float creditsY = photoY + photoHeight + padding;
            float contentHeight = creditsY + StartPixels(127) + padding;

            if (interactive) startScroll = GUI.BeginScrollView(viewport, startScroll,
                new Rect(0, 0, contentWidth, contentHeight));
            else GUI.BeginGroup(viewport);

            DrawStartBrand(new Rect(padding, padding, brandWidth, brandHeight));
            float numberX = separateNumber ? padding : contentWidth - padding - numberWidth;
            DrawStartNumber(new Rect(numberX, numberY, numberWidth, numberHeight));
            GUI.Label(new Rect(padding, titleY, innerWidth, titleHeight), title, startHeading);
            DrawStartActions(new Rect(padding, actionY, innerWidth, actionHeight), interactive);
            DrawStartPhoto(new Rect(padding, photoY, innerWidth, photoHeight));
            DrawStartCredits(new Rect(padding, creditsY, innerWidth, StartPixels(127)));

            if (interactive) GUI.EndScrollView();
            else GUI.EndGroup();
        }

        private void DrawStartBrand(Rect badge)
        {
            int padding = StartPixels(10);
            float dividerX = Mathf.Round(badge.x + badge.width * 0.43f);
            float iconWidth = StartPixels(38);
            Fill(badge, Color.white);
            if (universityEmblem != null)
                GUI.DrawTexture(Rect.MinMaxRect(badge.x + padding, badge.y + padding,
                    dividerX - padding, badge.yMax - padding), universityEmblem, ScaleMode.ScaleToFit, true);
            Fill(new Rect(dividerX, badge.y + padding, 1, badge.height - 2 * padding), new Color32(189, 204, 217, 255));
            if (departmentEmblem != null)
                GUI.DrawTexture(new Rect(dividerX + padding, badge.y + padding, iconWidth, badge.height - 2 * padding),
                    departmentEmblem, ScaleMode.ScaleToFit, true);
            float labelX = dividerX + padding + iconWidth + StartPixels(7);
            GUI.Label(new Rect(labelX, badge.y, badge.xMax - labelX - StartPixels(5), badge.height),
                "Кафедра\nОбщей Физики", startBrand);
        }

        private void DrawStartNumber(Rect rect)
        {
            Fill(rect, StartNumberFill);
            GUI.Label(rect, "Работа № 40", startNumber);
        }

        private void DrawStartActions(Rect firstRow, bool interactive)
        {
            int gap = StartPixels(10);
            float primary = Mathf.Round((firstRow.width - gap) * 0.64f);
            if (StartButton(new Rect(firstRow.x, firstRow.y, primary, firstRow.height), "Начать лабораторную", interactive, true))
                StartExperiment();
            if (StartButton(new Rect(firstRow.x + primary + gap, firstRow.y, firstRow.width - primary - gap, firstRow.height),
                "Обучение", interactive)) StartTutorial();

            float rowY = firstRow.yMax + gap;
            float cell = Mathf.Floor((firstRow.width - 2 * gap) / 3);
            if (StartButton(new Rect(firstRow.x, rowY, cell, firstRow.height), "Справка", interactive)) OpenMenuHelp();
            if (StartButton(new Rect(firstRow.x + cell + gap, rowY, cell, firstRow.height), "Настройки", interactive))
                OpenCameraSettings(false);
            float last = firstRow.x + 2 * (cell + gap);
            if (StartButton(new Rect(last, rowY, firstRow.xMax - last, firstRow.height), "Выход", interactive)) Quit();
        }

        private bool StartButton(Rect rect, string label, bool interactive, bool primary = false)
        {
            bool hover = interactive && rect.Contains(Event.current.mousePosition);
            if (primary) Fill(rect, hover ? MenuAccentHover : MenuAccent);
            else
            {
                Fill(rect, hover ? MenuAccent : MenuBorder);
                Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                    hover ? MenuBorder : StartButtonFill);
            }
            GUIStyle style = primary ? startPrimary : startSecondary;
            if (interactive) return GUI.Button(rect, label, style);
            GUI.Label(rect, label, style);
            return false;
        }

        private void DrawStartPhoto(Rect rect)
        {
            Fill(rect, MenuBorder);
            float captionHeight = StartPixels(37);
            var image = new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - captionHeight - 1);
            if (menuBench != null) GUI.DrawTexture(image, menuBench, ScaleMode.ScaleAndCrop, false);
            var caption = new Rect(rect.x + 1, rect.yMax - captionHeight, rect.width - 2, captionHeight - 1);
            Fill(caption, MenuBackground);
            int inset = StartPixels(12);
            GUI.Label(new Rect(caption.x + inset, caption.y, caption.width - 2 * inset, caption.height),
                "Термостенд С3-ТТ01, АВ1 и ГН3", startLabel);
        }

        private void DrawStartCredits(Rect rect)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, 1), MenuBorder);
            float column = Mathf.Floor(rect.width / 2);
            float headingY = rect.y + StartPixels(12), bodyY = rect.y + StartPixels(43);
            float inset = StartPixels(10);
            GUI.Label(new Rect(rect.x, headingY, column - inset, StartPixels(24)), "Авторы", startLabel);
            GUI.Label(new Rect(rect.x + column, headingY, column - inset, StartPixels(24)), "Руководители", startLabel);
            var authors = new Rect(rect.x, bodyY, column - inset, StartPixels(69));
            var supervisors = new Rect(rect.x + column, bodyY, column - inset, StartPixels(46));
            GUI.Label(authors, "Закутько А. А.\nТимофеев К. А.\nШахрай А. А.", startCopy);
            GUI.Label(supervisors, "Баранов А. В.\nХристофоров В. В.", startCopy);
        }
    }
}
