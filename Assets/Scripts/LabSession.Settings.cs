using UnityEngine;

namespace Lab40
{
    public sealed partial class LabSession
    {
        private const float DefaultViewAngle = 46f;
        private const float DefaultSensitivity = 1f;
        private const float MinZoom = 1.4f, MaxZoom = 4.5f;
        private const string SensitivityKey = "Lab40.Camera.Sensitivity";
        private const string AngleKey = "Lab40.Camera.FieldOfView";
        private const string ZoomKey = "Lab40.Camera.Zoom";

        private float fieldOfView, mouseSensitivity, zoomMultiplier;
        private float pendingAngle, pendingSensitivity, pendingZoom;
        private GUIStyle cameraSliderTrack, cameraSliderThumb;
        private Vector2 cameraSettingsScroll;

        private static float DefaultZoom => Mathf.Tan(DefaultViewAngle * Mathf.Deg2Rad / 2) / Mathf.Tan(10f * Mathf.Deg2Rad);
        private float MagnifiedAngle =>
            Mathf.Rad2Deg * 2 * Mathf.Atan(Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2) / zoomMultiplier);

        private static float LoadCameraValue(string key, float fallback, float min, float max)
        {
            float saved = PlayerPrefs.GetFloat(key, fallback);
            return float.IsNaN(saved) ? fallback : Mathf.Clamp(saved, min, max);
        }

        private void LoadCameraSettings()
        {
            fieldOfView = LoadCameraValue(AngleKey, DefaultViewAngle, 35f, 80f);
            mouseSensitivity = LoadCameraValue(SensitivityKey, DefaultSensitivity, 0.2f, 3f);
            zoomMultiplier = LoadCameraValue(ZoomKey, DefaultZoom, MinZoom, MaxZoom);
            observer.fieldOfView = fieldOfView;
        }

        private void OpenCameraSettings(bool fromBench)
        {
            if (fromBench) OpenMenu();
            if (InTutorial) tutorialOpenedSettings = true;
            returnToSession = fromBench;
            pendingAngle = fieldOfView;
            pendingSensitivity = mouseSensitivity;
            pendingZoom = zoomMultiplier;
            cameraSettingsScroll = Vector2.zero;
            menuPage = MenuPage.Settings;
        }

        private void ApplyCameraSettings()
        {
            fieldOfView = pendingAngle;
            mouseSensitivity = pendingSensitivity;
            zoomMultiplier = pendingZoom;
            observer.fieldOfView = fieldOfView;
            PlayerPrefs.SetFloat(AngleKey, fieldOfView);
            PlayerPrefs.SetFloat(SensitivityKey, mouseSensitivity);
            PlayerPrefs.SetFloat(ZoomKey, zoomMultiplier);
            PlayerPrefs.Save();
            BackMenuPage();
        }

        private float CameraSlider(Rect row, string label, string valueText, float value, float min, float max, float step)
        {
            int inset = Ui(12), button = Ui(38), gap = Ui(8);
            float left = row.x + inset, right = row.xMax - inset;
            Fill(row, MenuBackground);
            float labelHeight = Ui(45), valueWidth = Ui(80);
            GUI.Label(new Rect(left, row.y + Ui(3), right - left - valueWidth - gap, labelHeight), label, hudSection);
            GUI.Label(new Rect(right - valueWidth, row.y + Ui(3), valueWidth, labelHeight), valueText, readingValue);
            float buttonY = row.y + Ui(49);
            bool subtract = PanelButton(new Rect(left, buttonY, button, button), "−");
            float sliderLeft = left + button + gap;
            var slider = new Rect(sliderLeft, buttonY + Ui(3), right - sliderLeft - button - gap, button - Ui(6));
            if (cameraSliderTrack == null)
            {
                cameraSliderTrack = new GUIStyle { name = "Lab40 Camera Track" };
                cameraSliderThumb = new GUIStyle { name = "Lab40 Camera Thumb" };
            }
            float thumbWidth = Ui(14);
            cameraSliderThumb.fixedWidth = thumbWidth;
            value = GUI.HorizontalSlider(slider, value, min, max, cameraSliderTrack, cameraSliderThumb);
            bool add = PanelButton(new Rect(right - button, buttonY, button, button), "+");
            value = Mathf.Clamp(value + (add ? step : subtract ? -step : 0), min, max);

            float thumbX = Mathf.Round(slider.x + (slider.width - thumbWidth) * Mathf.InverseLerp(min, max, value));
            float trackHeight = Ui(5), thumbHeight = Ui(23);
            float trackY = Mathf.Round(slider.center.y - trackHeight / 2);
            Fill(new Rect(slider.x, trackY, slider.width, trackHeight), MenuBorder);
            Fill(new Rect(slider.x, trackY, thumbX + thumbWidth / 2 - slider.x, trackHeight), MenuAccent);
            Fill(new Rect(thumbX, Mathf.Round(slider.center.y - thumbHeight / 2), thumbWidth, thumbHeight), MenuInk);
            return value;
        }

        private void DrawCameraSettings()
        {
            int margin = Ui(12), inset = Ui(16), gap = Ui(8), buttonHeight = Ui(46);
            float width = Mathf.Min(Ui(710), Screen.width - 2 * margin);
            float innerWidth = width - 2 * inset;
            float closeWidth = Ui(104);
            var heading = new GUIContent("Настройки камеры");
            float titleWidth = innerWidth - closeWidth - gap;
            float titleHeight = Mathf.Max(buttonHeight, Mathf.Ceil(hudHeading.CalcHeight(heading, titleWidth)));
            float header = titleHeight + inset + gap;
            float footer = buttonHeight + inset + gap;

            GUIStyle scrollbar = GUI.skin.verticalScrollbar;
            float gutter = Mathf.Max(Ui(19), scrollbar.fixedWidth + scrollbar.margin.horizontal);
            float contentWidth = innerWidth - gutter, row = Ui(96);
            var tips = new GUIContent("[+ / −] Высота камеры     [ПКМ + колесо] Приближение");
            float tipsHeight = Mathf.Ceil(hudMuted.CalcHeight(tips, contentWidth)) + gap;
            float contentHeight = 3 * (row + gap) + tipsHeight;
            float body = Mathf.Max(1f, Mathf.Min(contentHeight, Screen.height - 2 * margin - header - footer));
            float height = header + body + footer;
            float x = Mathf.Round((Screen.width - width) / 2), y = Mathf.Round((Screen.height - height) / 2);
            float left = x + inset;

            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color32(7, 13, 24, 209));
            DrawSurface(new Rect(x, y, width, height));
            GUI.Label(new Rect(left, y + inset, titleWidth, titleHeight), heading, hudHeading);
            if (PanelButton(new Rect(x + width - inset - closeWidth, y + inset, closeWidth, buttonHeight), "Закрыть"))
            {
                BackMenuPage();
                return;
            }

            var viewport = new Rect(left, y + header, innerWidth, body);
            cameraSettingsScroll = GUI.BeginScrollView(viewport, cameraSettingsScroll, new Rect(0, 0, contentWidth, contentHeight));
            pendingAngle = CameraSlider(new Rect(0, 0, contentWidth, row), "Угол обзора камеры", $"{pendingAngle:0}°",
                pendingAngle, 35f, 80f, 1f);
            pendingSensitivity = CameraSlider(new Rect(0, row + gap, contentWidth, row), "Чувствительность мыши", $"{pendingSensitivity:0.00}×",
                pendingSensitivity, 0.2f, 3f, 0.05f);
            pendingZoom = CameraSlider(new Rect(0, 2 * (row + gap), contentWidth, row), "Приближение лупы", $"{pendingZoom:0.00}×",
                pendingZoom, MinZoom, MaxZoom, 0.1f);
            GUI.Label(new Rect(0, 3 * (row + gap), contentWidth, tipsHeight), tips, hudMuted);
            GUI.EndScrollView();

            float buttonY = viewport.yMax + gap, resetWidth = Mathf.Floor((innerWidth - gap) / 2);
            if (PanelButton(new Rect(left, buttonY, resetWidth, buttonHeight), "Сбросить по умолчанию"))
            {
                pendingAngle = DefaultViewAngle;
                pendingSensitivity = DefaultSensitivity;
                pendingZoom = DefaultZoom;
            }
            if (PanelButton(new Rect(left + resetWidth + gap, buttonY, innerWidth - resetWidth - gap, buttonHeight),
                "Применить и закрыть")) ApplyCameraSettings();
        }
    }
}
