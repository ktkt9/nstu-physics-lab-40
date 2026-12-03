using UnityEngine;

namespace Lab40
{
    public sealed partial class LabSession
    {
        private enum TutorialStep
        {
            Aim, Move, Inspect, FirstLead, Circuit, Power, Ranges, Current, Temperature, Reference
        }

        private static readonly (string Title, string Action)[] TutorialLessons =
        {
            ("Осмотрите установку", "Поверните камеру мышью и наведите прицел на отмеченное гнездо ГН3 +. Если его не видно, нажмите 3."),
            ("Перемещение и высота", "Сделайте шаг клавишами WASD или стрелками. Затем измените высоту камеры клавишей + или −."),
            ("Крупный план приборов", "Нажмите 1 для вида АВ1, затем 2 для вида термостата. Для лупы удерживайте ПКМ. Колесо меняет её приближение."),
            ("Первый провод", "Нажмите 3. Щёлкните ЛКМ по ГН3 +, затем нажмите 1 и щёлкните по АВ1 I. Backspace отменяет выбор гнезда."),
            ("Соберите измерительную цепь", "Подключите оставшиеся четыре провода по памятке Tab / H. Повторный выбор двух концов снимает провод. R снимает все провода."),
            ("Включите приборы", "Нажмите красную кнопку «Сеть» на ГН3 и АВ1. На ГН3 нажмите переключатель режима под первой парой гнёзд. Должен загореться индикатор ГТ."),
            ("Пределы и единицы", "На АВ1 попробуйте обе кнопки пределов и обе кнопки единиц. Предел также меняется колесом. Верните пределы 20 мА и 2 В."),
            ("Установите ток", "Наведите прицел на ручку тока ГН3 и выставьте по амперметру около 2 мА. Вращайте колесо или тяните ручку ЛКМ. Удерживайте Shift для точной регулировки."),
            ("Управление температурой", "Нажмите 2. Включите и выключите обдув. Выставьте на термостате 300 К или выше. Сравните текущую температуру и уставку в верхней строке."),
            ("Справка и настройки", "Откройте управление (I), памятку (Tab или H), таблицу (M) и настройки камеры (O). Home возвращает общий вид.")
        };

        private bool InTutorial { get; set; }
        private TutorialStep tutorialStep;
        private BenchControl tutorialSource, tutorialMeter;
        private bool tutorialLooked, tutorialAimedAtSocket, tutorialMoved, tutorialRaised, tutorialZoomed,
                     tutorialMeterView, tutorialStandView, tutorialUsedFan,
                     tutorialChangedAmpRange, tutorialChangedVoltRange, tutorialChangedAmpUnits, tutorialChangedVoltUnits,
                     tutorialOpenedControls, tutorialOpenedMemo, tutorialOpenedMaterials, tutorialOpenedSettings;

        private void StartTutorial()
        {
            sample = calibration.MakeSample();
            internalSpecimen.SetActive(true);
            tutorialSource = System.Array.Find(controls, control => control.kind == ControlKind.Socket && control.node == Node.SourcePlus);
            tutorialMeter = System.Array.Find(controls, control => control.kind == ControlKind.Socket && control.node == Node.AmpInput);
            tutorialStep = TutorialStep.Aim;
            InTutorial = true;
            Refresh();
            ContinueSession();
        }

        private void MarkTutorialSocket()
        {
            BenchControl target = null;
            if (tutorialStep == TutorialStep.Aim) target = tutorialSource;
            if (tutorialStep == TutorialStep.FirstLead && !HasTrainingLead())
                target = wiring.Selected == tutorialSource ? tutorialMeter : tutorialSource;
            if (target == null) return;

            Vector3 pixel = observer.WorldToScreenPoint(target.transform.position);
            if (pixel.z <= 0) return;
            MarkSocket(pixel, MenuAccent);
        }

        private bool HasTrainingLead()
        {
            foreach (Lead lead in wiring.Electrical)
                if ((lead.A == Node.SourcePlus && lead.B == Node.AmpInput) ||
                    (lead.B == Node.SourcePlus && lead.A == Node.AmpInput))
                    return true;
            return false;
        }

        private bool TutorialStepComplete()
        {
            switch (tutorialStep)
            {
                case TutorialStep.Aim: return tutorialLooked && tutorialAimedAtSocket;
                case TutorialStep.Move: return tutorialMoved && tutorialRaised;
                case TutorialStep.Inspect: return tutorialMeterView && tutorialStandView && tutorialZoomed;
                case TutorialStep.FirstLead: return HasTrainingLead();
                case TutorialStep.Circuit: return circuitReady;
                case TutorialStep.Power: return generatorOn && meterOn && currentMode;
                case TutorialStep.Ranges:
                    return tutorialChangedAmpRange && tutorialChangedVoltRange &&
                           tutorialChangedAmpUnits && tutorialChangedVoltUnits &&
                           ampScale == 2 && voltScale == 2 && !microamps && !millivolts;
                case TutorialStep.Current:
                    return generatorOn && meterOn && currentMode && !microamps && circuitReady &&
                        double.TryParse(ampsText, System.Globalization.NumberStyles.Float,
                                        System.Globalization.CultureInfo.InvariantCulture, out double milliamps) &&
                        milliamps >= 1.9 && milliamps <= 2.1;
                case TutorialStep.Temperature: return tutorialUsedFan && !fanOn && settingK >= 300f;
                case TutorialStep.Reference:
                    return tutorialOpenedControls && tutorialOpenedMemo && tutorialOpenedMaterials && tutorialOpenedSettings;
            }
            return false;
        }

        private bool UpdateTutorial()
        {
            if (Input.GetKeyDown(KeyCode.B))
            {
                if (tutorialStep != TutorialStep.Aim) tutorialStep--;
                return true;
            }
            if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter)) return false;
            if (tutorialStep != TutorialStep.Reference) tutorialStep++;
            else
            {
                OpenMenu();
                menuPage = MenuPage.EndTutorial;
            }
            return true;
        }

        private void DrawTutorial(float top)
        {
            int stepIndex = (int)tutorialStep;
            var lesson = TutorialLessons[stepIndex];
            bool done = TutorialStepComplete();
            int margin = Ui(12), inset = Ui(16), line = Ui(28);
            float width = Mathf.Min(Ui(480), Mathf.Max(Mathf.Round(Screen.width * 0.54f),
                Mathf.Min(Ui(300), Screen.width - 2 * margin)));
            float x = Screen.width - width - margin;
            float textWidth = width - 2 * inset;
            float titleHeight = Mathf.Max(Ui(30), Mathf.Ceil(hudHeading.CalcHeight(new GUIContent(lesson.Title), textWidth)));
            float actionTop = Ui(56) + titleHeight;
            float actionHeight = Mathf.Ceil(hud.CalcHeight(new GUIContent(lesson.Action), textWidth)) + Ui(4);
            float footer = actionTop + actionHeight + Ui(11);
            float height = footer + 2 * line + inset;
            top = Mathf.Max(margin, Mathf.Min(top, Screen.height - height - margin));
            Rect box = new Rect(x, top, width, Mathf.Min(height, Screen.height - 2 * margin));
            DrawSurface(box);
            GUI.BeginGroup(box);
            float left = inset;
            top = 0;
            GUI.Label(new Rect(left, top + Ui(9), textWidth, line), $"Обучение · шаг {stepIndex + 1} из {TutorialLessons.Length}", hudMuted);
            int segmentGap = Ui(3);
            float segmentWidth = (textWidth + segmentGap) / TutorialLessons.Length;
            for (int i = 0; i < TutorialLessons.Length; ++i)
            {
                float segmentX = Mathf.Round(left + segmentWidth * i);
                float end = Mathf.Round(left + segmentWidth * (i + 1)) - segmentGap;
                Fill(new Rect(segmentX, top + Ui(39), end - segmentX, Ui(3)), i <= stepIndex ? MenuAccent : MenuBorder);
            }
            GUI.Label(new Rect(left, top + Ui(46), textWidth, titleHeight), lesson.Title, hudHeading);
            GUI.Label(new Rect(left, top + actionTop, textWidth, actionHeight), lesson.Action, hud);
            Fill(new Rect(left, top + footer - Ui(5), textWidth, 1), MenuBorder);
            GUI.Label(new Rect(left, top + footer, textWidth, line), done ? "Выполнено" : "Выполните действие", done ? hudSection : hudMuted);
            GUI.Label(new Rect(left, top + footer + line, textWidth, line), done ? "[Enter] Далее   [B] Назад" : "[Enter] Пропустить   [B] Назад", hudMuted);
            GUI.EndGroup();
        }

        private void DrawTutorialCompletion()
        {
            DrawConfirmation("Выйти из обучения?", "В меню можно запустить лабораторную с новым образцом.",
                "Вернуться в меню", ReloadBench, "Продолжить обучение", ContinueSession);
        }
    }
}
