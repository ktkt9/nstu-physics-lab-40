using UnityEngine;

namespace Lab40
{
    public sealed partial class LabSession
    {
        private static readonly int[] MethodPageNumbers = { 22, 23, 24, 25, 77 };
        private const float MinMethodZoom = 0.5f;
        private const float MaxMethodZoom = 2f;
        private bool methodOpen;
        private int methodPage;
        private float methodZoom;
        private Vector2 methodScroll;
        private Texture2D methodTexture;

        private void OpenMethodPdf()
        {
            methodOpen = true;
            methodPage = 0;
            methodZoom = 1f;
            LoadMethodPage();
            SetPointer(false);
        }

        private void CloseMethodReader()
        {
            methodOpen = false;
            ReleaseMethodPage();
        }

        private void UpdateMethodReader()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) CloseMethodReader();
            else if (Input.GetKeyDown(KeyCode.LeftArrow)) TurnMethodPage(-1);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) TurnMethodPage(1);
        }

        private void TurnMethodPage(int direction)
        {
            int nextPage = Mathf.Clamp(methodPage + direction, 0, MethodPageNumbers.Length - 1);
            if (nextPage == methodPage) return;
            methodPage = nextPage;
            LoadMethodPage();
        }

        private void LoadMethodPage()
        {
            ReleaseMethodPage();
            methodScroll = Vector2.zero;
            methodTexture = Resources.Load<Texture2D>($"Lab40Method/Page{MethodPageNumbers[methodPage]}");
        }

        private void ReleaseMethodPage()
        {
            if (methodTexture != null) Resources.UnloadAsset(methodTexture);
            methodTexture = null;
        }

        private void DrawMethodReader()
        {
            const string heading = "Методичка · ЛР № 40";
            int margin = Ui(12), padding = Ui(12), gap = Ui(6);
            int rowHeight = Ui(34), closeWidth = Ui(100);
            float width = Mathf.Min(Screen.width - 2 * margin, Ui(1020));
            var window = new Rect(Mathf.Round((Screen.width - width) / 2), margin, width, Screen.height - 2 * margin);
            float left = window.x + padding, right = window.xMax - padding;
            float y = window.y + padding;
            float titleWidth = right - left - closeWidth - gap;

            Fill(new Rect(0, 0, Screen.width, Screen.height), Dark);
            DrawSurface(window);
            GUI.Label(new Rect(left, y, titleWidth, rowHeight),
                titleWidth >= hudHeading.CalcSize(new GUIContent(heading)).x ? heading : "Методичка", hudHeading);
            if (MethodButton(new Rect(right - closeWidth, y, closeWidth, rowHeight), "Закрыть"))
            {
                CloseMethodReader();
                return;
            }

            y += rowHeight + gap;
            int arrowWidth = Ui(34), pageLabelWidth = Ui(124), fitWidth = Ui(100);
            float pageNavWidth = 2 * (arrowWidth + gap) + pageLabelWidth;
            float zoomWidth = 2 * (arrowWidth + gap) + fitWidth;
            if (MethodButton(new Rect(left, y, arrowWidth, rowHeight), "←", methodPage > 0)) TurnMethodPage(-1);
            if (MethodButton(new Rect(left + pageNavWidth - arrowWidth, y, arrowWidth, rowHeight), "→",
                methodPage < MethodPageNumbers.Length - 1)) TurnMethodPage(1);
            GUI.Label(new Rect(left + arrowWidth + gap, y, pageLabelWidth, rowHeight),
                $"{methodPage + 1} / {MethodPageNumbers.Length} · стр. {MethodPageNumbers[methodPage]}", hudCentered);

            if (right - left < pageNavWidth + zoomWidth + gap) y += rowHeight + gap;
            float zoomLeft = right - zoomWidth;
            if (MethodButton(new Rect(zoomLeft, y, arrowWidth, rowHeight), "−", methodZoom > MinMethodZoom))
                SetMethodZoom(methodZoom - 0.25f);
            if (MethodButton(new Rect(right - arrowWidth, y, arrowWidth, rowHeight), "+", methodZoom < MaxMethodZoom))
                SetMethodZoom(methodZoom + 0.25f);
            string zoomLabel = methodZoom == 1f ? "По ширине" : $"{methodZoom * 100:0} %";
            if (MethodButton(new Rect(zoomLeft + arrowWidth + gap, y, fitWidth, rowHeight), zoomLabel))
                SetMethodZoom(1f);

            y += rowHeight + padding;
            var viewport = new Rect(left, y, right - left, Mathf.Max(1, window.yMax - y - padding));
            DrawMethodPage(viewport);
        }

        private bool MethodButton(Rect rect, string label, bool available = true)
        {
            if (available) return PanelButton(rect, label);
            Color previous = GUI.contentColor;
            GUI.contentColor = MenuMuted;
            GUI.Label(rect, label, hudCentered);
            GUI.contentColor = previous;
            return false;
        }

        private void SetMethodZoom(float zoom)
        {
            if (zoom == methodZoom) return;
            methodScroll *= zoom / methodZoom;
            methodZoom = zoom;
        }

        private void DrawMethodPage(Rect viewport)
        {
            Fill(viewport, MenuBackground);
            if (methodTexture == null)
            {
                GUI.Label(viewport, "Страница методички недоступна.", hudCentered);
                return;
            }

            int inset = Ui(10);
            GUIStyle scrollbar = GUI.skin.verticalScrollbar;
            float gutter = Mathf.Max(Ui(18), scrollbar.fixedWidth + scrollbar.margin.left + scrollbar.margin.right);
            float visibleWidth = Mathf.Max(1, viewport.width - gutter);
            float pageWidth = Mathf.Max(1, Mathf.Round((visibleWidth - 2 * inset) * methodZoom));
            float pageHeight = Mathf.Round(pageWidth * methodTexture.height / methodTexture.width);
            float contentWidth = Mathf.Max(visibleWidth, pageWidth + 2 * inset);
            var content = new Rect(0, 0, contentWidth, pageHeight + 2 * inset);
            methodScroll = GUI.BeginScrollView(viewport, methodScroll, content, false, true);
            var pageRect = new Rect(Mathf.Round((contentWidth - pageWidth) / 2), inset, pageWidth, pageHeight);
            GUI.DrawTexture(pageRect, methodTexture, ScaleMode.ScaleToFit, false);
            GUI.EndScrollView();
        }
    }
}
