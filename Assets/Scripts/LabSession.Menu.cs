using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lab40
{
    public sealed partial class LabSession
    {
        [SerializeField] private Texture2D menuBench;
        [SerializeField] private Texture2D universityEmblem;
        [SerializeField] private Texture2D departmentEmblem;

        private static readonly Color MenuBackground = new Color32(7, 13, 24, 255);
        private static readonly Color MenuSurface = new Color32(15, 26, 44, 255);
        private static readonly Color MenuBorder = new Color32(43, 66, 88, 255);
        private static readonly Color MenuInk = new Color32(240, 246, 251, 255);
        private static readonly Color MenuMuted = new Color32(171, 190, 209, 255);
        private static readonly Color MenuAccent = new Color32(111, 230, 215, 255);
        private static readonly Color MenuAccentHover = new Color32(153, 246, 232, 255);

        private const float MenuWidth = 1184, MenuHeight = 688;
        private enum MenuPage { Main, Settings, Help, Restart, EndTutorial }
        private MenuPage menuPage;
        private bool returnToSession;
        private float menuScale;
        private Vector2 menuOrigin;
        private GUIStyle menuHeading, menuNumber, menuOverline, menuCopy, menuCaption;
        private GUIStyle menuBrand, menuPrimaryButton, menuSecondaryButton;
        private Vector2 confirmationScroll;
        private MenuPage displayedConfirmation;

        private GUIStyle MenuText(int size, Color color, FontStyle weight = FontStyle.Normal,
                                  TextAnchor align = TextAnchor.MiddleLeft)
        {
            return InterfaceText(Mathf.Max(1, Mathf.RoundToInt(size * menuScale)), color,
                weight == FontStyle.Bold, align);
        }

        private void MenuStyles(float scale)
        {
            if (menuHeading != null && scale == menuScale) return;
            menuScale = scale;
            menuHeading = MenuText(43, MenuInk, FontStyle.Bold);
            menuNumber = MenuText(21, MenuAccent, FontStyle.Bold);
            menuOverline = MenuText(17, MenuMuted, FontStyle.Bold);
            menuCopy = MenuText(19, MenuInk);
            menuCaption = MenuText(17, MenuMuted);
            menuBrand = MenuText(14, MenuSurface, FontStyle.Bold);
            menuPrimaryButton = MenuText(19, MenuBackground, FontStyle.Bold, TextAnchor.MiddleCenter);
            menuSecondaryButton = MenuText(18, MenuInk, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private Rect MenuRect(float x, float y, float width, float height)
        {
            float left = Mathf.Round(menuOrigin.x + x * menuScale);
            float top = Mathf.Round(menuOrigin.y + y * menuScale);
            float right = Mathf.Round(menuOrigin.x + (x + width) * menuScale);
            float bottom = Mathf.Round(menuOrigin.y + (y + height) * menuScale);
            return new Rect(left, top, Mathf.Max(1, right - left), Mathf.Max(1, bottom - top));
        }

        private void DrawMenu()
        {
            // Size glyphs for the current Game view before drawing, without scaling their rasterized output.
            float scale = Mathf.Min(Screen.width / (MenuWidth + 32), Screen.height / (MenuHeight + 32));
            MenuStyles(scale);
            menuOrigin = new Vector2((Screen.width - MenuWidth * scale) / 2,
                                     (Screen.height - MenuHeight * scale) / 2);

            if (SessionActive) DrawPauseMenuBackground();
            else
            {
                DrawStartScreen(menuPage == MenuPage.Main);
                if (menuPage == MenuPage.Main) return;
            }
            switch (menuPage)
            {
                case MenuPage.Settings: DrawCameraSettings(); break;
                case MenuPage.Help: DrawPanel(menuHelpPanel); break;
                case MenuPage.Restart: DrawResetConfirmation(); break;
                case MenuPage.EndTutorial: DrawTutorialCompletion(); break;
                default: DrawPauseActions(); break;
            }
        }

        private void DrawPauseMenuBackground()
        {
            Fill(new Rect(0, 0, Screen.width, Screen.height), MenuBackground);
            Fill(MenuRect(0, 0, MenuWidth, MenuHeight), MenuBorder);
            Fill(MenuRect(1, 1, MenuWidth - 2, MenuHeight - 2), MenuSurface);
            DrawMenuHeader();
            DrawMenuBench();
            GUI.Label(MenuRect(44, 151, 470, 30), "Работа № 40", menuNumber);
            GUI.Label(MenuRect(42, 185, 516, 179),
                "Определение ширины\nзапрещённой зоны\nполупроводника", menuHeading);
            DrawMenuCredits();
        }

        private void DrawMenuHeader()
        {
            Fill(MenuRect(44, 47, 26, 3), MenuAccent);
            GUI.Label(MenuRect(44, 58, 525, 24), "Виртуальная физическая лабораторная работа", menuOverline);
            Fill(MenuRect(44, 111, 1096, 1), MenuBorder);

            Fill(MenuRect(820, 25, 320, 68), Color.white);
            if (universityEmblem != null)
                GUI.DrawTexture(MenuRect(834, 37, 108, 44), universityEmblem, ScaleMode.ScaleToFit, true);
            Fill(MenuRect(958, 36, 1, 46), new Color32(189, 204, 217, 255));
            if (departmentEmblem != null)
                GUI.DrawTexture(MenuRect(973, 37, 43, 44), departmentEmblem, ScaleMode.ScaleToFit, true);
            GUI.Label(MenuRect(1024, 37, 109, 44), "Кафедра\nОбщей Физики", menuBrand);
        }

        private void DrawMenuBench()
        {
            Fill(MenuRect(568, 143, 572, 502), MenuBorder);
            Rect photo = MenuRect(569, 144, 570, 461);
            if (menuBench != null)
            {
                GUI.DrawTexture(photo, menuBench, ScaleMode.ScaleToFit, false);
            }
            Fill(MenuRect(569, 605, 570, 39), MenuBackground);
            GUI.Label(MenuRect(585, 605, 537, 39), "Стенд С3-ТТ01 и измерительные приборы", menuCaption);
        }

        private void DrawMenuCredits()
        {
            Fill(MenuRect(44, 508, 470, 1), MenuBorder);
            GUI.Label(MenuRect(44, 529, 224, 25), "Авторы", menuOverline);
            GUI.Label(MenuRect(290, 529, 224, 25), "Руководители", menuOverline);
            GUI.Label(MenuRect(44, 561, 224, 72), "Закутько А. А.\nТимофеев К. А.\nШахрай А. А.", menuCopy);
            GUI.Label(MenuRect(290, 561, 224, 48), "Баранов А. В.\nХристофоров В. В.", menuCopy);
        }

        private bool MenuButton(Rect rect, string text, bool primary = false)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            if (primary)
                Fill(rect, hovered ? MenuAccentHover : MenuAccent);
            else
            {
                Fill(rect, hovered ? MenuAccent : MenuBorder);
                Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                    hovered ? MenuBorder : MenuSurface);
            }

            return GUI.Button(rect, text, primary ? menuPrimaryButton : menuSecondaryButton);
        }

        private void DrawPauseActions()
        {
            if (MenuButton(MenuRect(44, 375, 258, 54), "Продолжить", true)) ContinueSession();
            if (MenuButton(MenuRect(314, 375, 200, 54), InTutorial ? "Выйти из обучения" : "Начать заново"))
                menuPage = InTutorial ? MenuPage.EndTutorial : MenuPage.Restart;

            if (MenuButton(MenuRect(44, 441, 147, 48), "Справка")) OpenMenuHelp();
            if (MenuButton(MenuRect(203, 441, 159, 48), "Настройки")) OpenCameraSettings(false);
            if (MenuButton(MenuRect(374, 441, 140, 48), "Выход")) Quit();
        }

        private void OpenMenuHelp()
        {
            OpenReferencePanel(LabPanel.Instructions);
            menuPage = MenuPage.Help;
        }

        private void BackMenuPage()
        {
            menuPage = MenuPage.Main;
            if (returnToSession)
            {
                returnToSession = false;
                ContinueSession();
            }
        }

        private void ReloadBench()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void DrawResetConfirmation()
        {
            DrawConfirmation("Начать опыт заново?", "Провода и настройки сбросятся. Для нового опыта будет выбран случайный образец.",
                "Начать заново", ReloadBench, "Вернуться", BackMenuPage);
        }

        private void DrawConfirmation(string title, string message, string confirm, Action onConfirm, string back, Action onBack)
        {
            if (displayedConfirmation != menuPage)
            {
                displayedConfirmation = menuPage;
                confirmationScroll = Vector2.zero;
            }
            int margin = Ui(12), padding = Ui(20), gap = Ui(10);
            float width = Mathf.Min(Ui(610), Screen.width - 2 * margin);
            float innerWidth = Mathf.Max(1, width - 2 * padding);
            float buttonWidth = Mathf.Max(1, Mathf.Floor((innerWidth - gap) / 2));
            float buttonHeight = Mathf.Max(Ui(45), Mathf.Ceil(Mathf.Max(
                panelPrimaryButton.CalcHeight(new GUIContent(confirm), buttonWidth),
                panelButton.CalcHeight(new GUIContent(back), buttonWidth))) + gap);
            float bodyLimit = Mathf.Max(1, Screen.height - 2 * margin - 2 * padding - gap - buttonHeight);
            var titleContent = new GUIContent(title);
            var messageContent = new GUIContent(message);
            float textWidth = innerWidth;
            float headingHeight = Mathf.Ceil(hudHeading.CalcHeight(titleContent, textWidth));
            float messageHeight = Mathf.Ceil(hud.CalcHeight(messageContent, textWidth));
            bool scroll = headingHeight + gap + messageHeight > bodyLimit;
            if (scroll)
            {
                GUIStyle scrollbar = GUI.skin.verticalScrollbar;
                textWidth = Mathf.Max(1, innerWidth - Mathf.Max(Ui(19), scrollbar.fixedWidth + scrollbar.margin.horizontal));
                headingHeight = Mathf.Ceil(hudHeading.CalcHeight(titleContent, textWidth));
                messageHeight = Mathf.Ceil(hud.CalcHeight(messageContent, textWidth));
            }
            float contentHeight = headingHeight + gap + messageHeight;
            float body = Mathf.Min(contentHeight, bodyLimit);
            float height = body + buttonHeight + gap + 2 * padding;
            var card = new Rect(Mathf.Round((Screen.width - width) / 2), Mathf.Round((Screen.height - height) / 2), width, height);
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color32(7, 13, 24, 193));
            DrawSurface(card);
            var viewport = new Rect(card.x + padding, card.y + padding, innerWidth, body);
            if (scroll) confirmationScroll = GUI.BeginScrollView(viewport, confirmationScroll, new Rect(0, 0, textWidth, contentHeight));
            else GUI.BeginGroup(viewport);
            GUI.Label(new Rect(0, 0, textWidth, headingHeight), titleContent, hudHeading);
            GUI.Label(new Rect(0, headingHeight + gap, textWidth, messageHeight), messageContent, hud);
            if (scroll) GUI.EndScrollView();
            else GUI.EndGroup();

            float y = viewport.yMax + gap;
            if (PanelButton(new Rect(viewport.x, y, buttonWidth, buttonHeight), confirm, true)) onConfirm();
            if (PanelButton(new Rect(viewport.x + buttonWidth + gap, y, innerWidth - buttonWidth - gap, buttonHeight), back)) onBack();
        }
    }
}
