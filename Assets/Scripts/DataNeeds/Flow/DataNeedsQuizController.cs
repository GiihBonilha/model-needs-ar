using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Cena DataNeedsQuizScene (2D, sem RA): revisão das 7 elicitações (3.1), resultado da conversa (3.2),
    /// introdução do quiz pelo mascote (3.3), quiz adaptativo (3.4–3.8: dica, pergunta guiada, explicação;
    /// 80/65/50/35), resultado final (4.1) e revisão do quiz (4.2). A tela aberta depende do estado salvo.
    /// </summary>
    public class DataNeedsQuizController : MonoBehaviour
    {
        public const string SceneName = "DataNeedsQuizScene";

        ModuleDefinition mod;
        DataNeedsConfig cfg;
        QuestionBank bank;
        DataNeedsSession session;
        DNPage page;

        // revisão
        int reviewIndex;
        float cardShownTime;

        // quiz
        QuizRecord current;
        QuizQuestion currentQ;
        readonly List<OptionView> optionViews = new List<OptionView>();
        string selectedOption;
        Button confirmButton;
        TextMeshProUGUI supportTitle, supportText, supportPoints;
        Image supportCard, supportPointsPill;
        float questionShownTime, supportShownTime;
        bool busy;

        void Start()
        {
            DataNeedsContentLoader.EnsureLoaded();
            mod = DataNeedsContentLoader.Module;
            cfg = DataNeedsContentLoader.Config;
            bank = DataNeedsContentLoader.Bank;
            session = DataNeedsSessionStore.EnsureCurrent();
            page = new DNPage("DataNeedsQuizCanvas");
            if (mod == null || bank == null)
            {
                page.NewBack("Voltar", () => SceneManager.LoadScene("MissionScene"), true);
                DNUI.Label(page.Content, "Não foi possível carregar o conteúdo do quiz.", DNUI.FText, DNUI.RedText);
                return;
            }
            Route();
        }

        void Route()
        {
            switch (session.state)
            {
                case SessionState.ConversationResult: ShowConversationResult(); break;
                case SessionState.QuizIntro: ShowQuizIntro(); break;
                case SessionState.QuizReady:
                case SessionState.QuestionActive:
                case SessionState.SupportHint:
                case SessionState.SupportGuided:
                case SessionState.QuestionClosed:
                    if (session.quizDrawn) ShowQuestion(); else ShowQuizIntro();
                    break;
                case SessionState.QuizCompleted:
                case SessionState.ResultReview:
                case SessionState.SessionCompleted:
                    ShowFinalResult(); break;
                default:
                    reviewIndex = Mathf.Clamp(session.reviewCardsSeen - 1, 0, mod.moments.Count - 1);
                    if (session.reviewCardsSeen == 0) reviewIndex = 0;
                    ShowReviewCard(); break;
            }
        }

        void Leave()
        {
            page.Popup("Sair da missão?", "Seu progresso fica salvo e você poderá retomar depois.",
                "Sair", () => { DataNeedsSessionStore.Save(); SceneManager.LoadScene("MissionScene"); },
                "Continuar", null);
        }

        // ================================================================ alternativas (questão e revisão)

        enum OptState { Idle, Selected, Wrong, Correct }

        class OptionView
        {
            public string id;
            public Button button;
            public Image bg, radio, check;
            public TextMeshProUGUI tag, text;

            public void Set(OptState s, string tagText)
            {
                Color fill, border, fg = DNUI.Text, tagColor = DNUI.TextGray, radioColor;
                string radioIcon = "radio-off";
                switch (s)
                {
                    case OptState.Selected: fill = DNUI.BlueLight; border = DNUI.Blue; radioColor = DNUI.Blue; radioIcon = "radio-on"; break;
                    case OptState.Wrong: fill = DNUI.RedLight; border = DNUI.Transparent; radioColor = DNUI.Red; fg = DNUI.RedDark; tagColor = DNUI.RedText; break;
                    case OptState.Correct: fill = DNUI.GreenLight; border = DNUI.Green; radioColor = DNUI.Green; radioIcon = "radio-on"; tagColor = DNUI.GreenText; break;
                    default: fill = DNUI.Surface; border = DNUI.Transparent; radioColor = DNUI.TextMuted; break;
                }
                bg.color = fill;
                DNUI.Ring(bg, border, 48, 6);
                radio.sprite = DNUI.IconSprite(s == OptState.Wrong ? "cross" : radioIcon);
                radio.color = radioColor;
                text.color = fg;
                check.gameObject.SetActive(s == OptState.Correct);
                tag.gameObject.SetActive(!string.IsNullOrEmpty(tagText));
                tag.text = tagText ?? "";
                tag.color = tagColor;
            }
        }

        static OptionView BuildOption(Transform parent, string id, string text)
        {
            var v = new OptionView { id = id };
            v.bg = DNUI.Box(parent, "Option_" + id, DNUI.Surface, 48);
            DNUI.HLayout(v.bg.gameObject, 30, new RectOffset(36, 36, 36, 36), TextAnchor.UpperLeft);
            v.radio = DNUI.Icon(v.bg.transform, "radio-off", DNUI.TextMuted, 54, "Radio");
            var col = DNUI.Column(v.bg.transform, 6);
            v.tag = DNUI.Label(col, "", DNUI.FTiny, DNUI.TextGray, true, TextAlignmentOptions.TopLeft, "Tag");
            v.tag.gameObject.SetActive(false);
            v.text = DNUI.Label(col, text, DNUI.FText, DNUI.Text, false, TextAlignmentOptions.TopLeft, "OptionText");
            var circle = DNUI.Box(v.bg.transform, "Check", DNUI.Green, 33);
            DNUI.Size(circle, 66, 66, 0, 66);
            circle.GetComponent<LayoutElement>().minWidth = 66;
            var ci = DNUI.Icon(circle.transform, "check", DNUI.White, 42);
            DNUI.Center(ci.rectTransform, 42);
            v.check = circle;
            circle.gameObject.SetActive(false);
            DNUI.Ring(v.bg, DNUI.Transparent, 48, 6);
            v.button = v.bg.gameObject.AddComponent<Button>();
            v.button.transition = Selectable.Transition.None;
            return v;
        }

        // ================================================================ 3.1 revisão por momento

        void ShowReviewCard()
        {
            CloseReviewTimer();
            DataNeedsSessionStore.SetState(SessionState.ReviewElicitations);
            int n = mod.moments.Count;
            var m = mod.moments[reviewIndex];
            var rec = session.FindMoment(m.momentId);
            var chosen = rec != null ? m.FindOption(rec.chosenOptionId) : null;
            var best = m.BestOption();
            session.reviewCardsSeen = Mathf.Max(session.reviewCardsSeen, reviewIndex + 1);
            DataNeedsSessionStore.Log("review_card", "interaction", m.momentId);
            DataNeedsSessionStore.Save();
            cardShownTime = Time.realtimeSinceStartup;

            page.NewProgress($"Revisão {reviewIndex + 1} de {n}", reviewIndex + 1, n, Leave, null, 744);
            var c = page.Content;
            DNPage.Title(c, "Resultado da elicitação");

            var ctx = DNUI.Card(c, DNUI.Surface, 36, 30, 6, "Contexto");
            DNUI.Label(ctx, "Contexto", DNUI.FCap, DNUI.TextGray);
            DNUI.Label(ctx, m.contextSummary, DNUI.FSmall, DNUI.Text);

            if (chosen != null)
            {
                bool isBest = chosen.optionId == best.optionId;
                OptionBlock(c, isBest ? "Sua escolha · elicitação completa" : "Sua escolha", chosen, isBest ? DNUI.Green : DNUI.Yellow);
                if (!string.IsNullOrEmpty(chosen.feedback))
                    DNUI.MascotNote(c, DNUI.BlueLight, "Feedback", chosen.feedback, out _, out _, "Feedback");
                if (!isBest) OptionBlock(c, "Elicitação completa", best, DNUI.Green);
            }
            else
            {
                DNUI.Label(c, "Você não escolheu uma pergunta neste momento.", DNUI.FSmall, DNUI.TextGray);
                OptionBlock(c, "Elicitação completa", best, DNUI.Green);
            }

            var nav = DNUI.Row(page.Footer, 30, TextAnchor.MiddleCenter, "Nav");
            var prev = DNUI.Btn(nav, "Anterior", DNUI.ButtonStyle.Secondary, () => { reviewIndex--; ShowReviewCard(); });
            prev.interactable = reviewIndex > 0;
            DNUI.Size(prev, -1, DNUI.BtnH, 1, DNUI.BtnH);
            bool last = reviewIndex == n - 1;
            var next = DNUI.Btn(nav, last ? "Ver resultado" : "Próximo", last ? DNUI.ButtonStyle.Yellow : DNUI.ButtonStyle.Primary, () =>
            {
                if (last) { CloseReviewTimer(); ShowConversationResult(); }
                else { reviewIndex++; ShowReviewCard(); }
            }, DNUI.BtnH, "Next", "arrow-right");
            DNUI.Size(next, -1, DNUI.BtnH, 1, DNUI.BtnH);
            page.ScrollTop();
        }

        void CloseReviewTimer()
        {
            if (cardShownTime <= 0f || mod == null) return;
            var rec = session.FindMoment(mod.moments[reviewIndex].momentId);
            if (rec != null) rec.reviewSeconds += Time.realtimeSinceStartup - cardShownTime;
            cardShownTime = 0f;
        }

        void OptionBlock(RectTransform parent, string title, ElicitationOption opt, Color border)
        {
            var box = DNUI.BorderCard(parent, border, DNUI.White, 48, 36, 24, "Option");
            DNUI.QualityColors(opt.quality, out var bg, out var fg);
            var head = DNUI.Row(box, 24, TextAnchor.MiddleLeft, "Head");
            var t = DNUI.Label(head, title, DNUI.FText, DNUI.Text, true);
            DNUI.Size(t, -1, -1, 1);
            DNUI.Pill(head, DNUI.QualityShort(opt.quality) + " · " + DNUI.Pts(opt.points), bg, fg, DNUI.FCap, "Pill", DNUI.QualityIcon(opt.quality));

            DNUI.Field(box, "Pergunta", opt.question, DNUI.FText, 0);
            bool many = opt.responseLines.Select(x => x.speaker).Distinct().Count() > 1;
            var answer = string.Join("\n", opt.responseLines.Select(l => (many ? "<b>" + mod.SpeakerName(l.speaker) + ":</b> " : "") + l.text));
            DNUI.Field(box, "Resposta obtida", answer, DNUI.FSmall, 0);
        }

        // ================================================================ 3.2 resultado da conversa

        void ShowConversationResult()
        {
            DataNeedsSessionStore.SetState(SessionState.ConversationResult);
            DataNeedsSessionStore.Save();
            page.NewPlain(true);
            var c = page.Content;
            c.GetComponent<VerticalLayoutGroup>().spacing = 42;
            DNPage.Title(c, "Resultado da conversa", DNUI.FH1);

            int shown = DataNeedsScoring.Display(session.conversationNorm);
            var big = DNUI.Row(c, 24, TextAnchor.LowerLeft, "Score");
            var num = DNUI.Label(big, shown.ToString(), 156, DNUI.Blue, true);
            num.enableWordWrapping = false;
            var of = DNUI.Label(big, "de " + cfg.conversationWeight + " pontos", DNUI.FBody, DNUI.TextGray);
            of.enableWordWrapping = false;
            of.margin = new Vector4(0, 0, 0, 18);
            DNUI.Bar(c, (float)(session.conversationNorm / Mathf.Max(1, cfg.conversationWeight)), DNUI.Blue, DNUI.BlueLight, 30);

            var list = DNUI.Column(c, 0, -1, "Counts");
            CountRow(list, "complete", "Completas", session.completeCount);
            CountRow(list, "partial", "Parciais", session.partialCount);
            CountRow(list, "weak", "Fracas", session.weakCount);

            DNUI.Label(c, $"Pontos brutos: {session.conversationRaw} de {DataNeedsScoring.ConversationRawMax(mod)}", DNUI.FCap, DNUI.TextGray);
            DNUI.MascotNote(c, DNUI.BlueLight, null,
                "Você viu as 7 elicitações completas. Elas servem de referência para a próxima etapa.", out _, out _, "Note");

            DNUI.Btn(page.Footer, "Continuar para o quiz", DNUI.ButtonStyle.Primary, ShowQuizIntro, DNUI.BtnH, "Continue", "arrow-right");
            DNUI.Btn(page.Footer, "Rever os cartões", DNUI.ButtonStyle.Secondary, () => { reviewIndex = 0; ShowReviewCard(); });
            page.ScrollTop();
        }

        void CountRow(RectTransform c, string quality, string label, int count)
        {
            int pts = mod.moments.Count > 0 ? mod.moments[0].options.Where(o => o.quality == quality).Select(o => o.points).FirstOrDefault() : 0;
            DNUI.QualityColors(quality, out var bg, out var fg);
            var row = DNUI.Row(c, 30, TextAnchor.MiddleLeft, "Count_" + quality);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 30, 30);
            var holder = DNUI.Node("PillHolder", row);
            DNUI.HLayout(holder.gameObject, 0);
            DNUI.Size(holder, 270, -1, 0);
            DNUI.Pill(holder, label, bg, fg);
            var t = DNUI.Label(row, count + (count == 1 ? " pergunta" : " perguntas"), DNUI.FText, DNUI.Text);
            DNUI.Size(t, -1, -1, 1);
            DNUI.Label(row, (count * pts) + " pts", DNUI.FText, DNUI.Text, true, TextAlignmentOptions.Right);
            DNUI.Divider(c);
        }

        // ================================================================ 3.3 introdução do quiz

        void ShowQuizIntro()
        {
            DataNeedsSessionStore.SetState(SessionState.QuizIntro);
            DataNeedsSessionStore.Save();
            page.NewHero("Mascote", "Hora do quiz", null, 0, 0, null);
            var c = page.Content;
            DNUI.Label(c, mod.quizTexts.intro, DNUI.FBody, DNUI.Text);
            IconRow(c, "list", cfg.questionsPerSession + " questões");
            IconRow(c, "star", "Até " + cfg.attemptPoints[0] + " pontos por questão");
            IconRow(c, "question", "Quanto menos ajuda, mais pontos");
            if (!string.IsNullOrEmpty(mod.quizTexts.introNote)) DNUI.Label(c, mod.quizTexts.introNote, DNUI.FSmall, DNUI.TextGray);
            DNUI.Btn(page.Footer, "Começar quiz", DNUI.ButtonStyle.Yellow, StartQuiz);
            page.ScrollTop();
        }

        static void IconRow(Transform c, string icon, string text)
        {
            var row = DNUI.Row(c, 30, TextAnchor.MiddleLeft, "IconRow");
            DNUI.IconTile(row, icon, 96);
            var t = DNUI.Label(row, text, DNUI.FText, DNUI.Text);
            DNUI.Size(t, -1, -1, 1);
        }

        void StartQuiz()
        {
            if (!session.quizDrawn)
            {
                var drawn = QuizDraw.Draw(bank, cfg, session.quizSeed);
                if (drawn == null)
                {
                    DataNeedsSessionStore.Log("bank_insufficient", "technical",
                        "elegíveis=" + QuizDraw.EligibleQuestions(bank, cfg).Count);
                    DataNeedsSessionStore.Save();
                    page.Popup("Quiz indisponível",
                        "O banco de questões não tem questões suficientes. Avise a equipe da pesquisa.", "Ok", null, null, null);
                    return;
                }
                session.quiz = drawn.Select((d, i) => new QuizRecord
                {
                    question_id = d.question_id, data_need = d.data_need, position = i + 1, option_order = d.option_order,
                }).ToList();
                session.quizDrawn = true;
                session.currentQuestion = 0;
                DataNeedsSessionStore.SetState(SessionState.QuizReady);
                DataNeedsSessionStore.Log("quiz_drawn", "interaction",
                    "seed=" + session.quizSeed + " ids=" + string.Join(",", drawn.Select(d => d.question_id)));
                DataNeedsSessionStore.Save();
            }
            ShowQuestion();
        }

        // ================================================================ 3.4–3.8 questão

        void ShowQuestion()
        {
            if (session.currentQuestion >= session.quiz.Count)
            {
                FinishQuiz();
                return;
            }
            current = session.quiz[session.currentQuestion];
            currentQ = bank.Find(current.question_id);
            if (currentQ == null)
            {
                DataNeedsSessionStore.Log("question_missing", "technical", current.question_id);
                session.currentQuestion++;
                ShowQuestion();
                return;
            }
            busy = false;
            selectedOption = null;
            if (!current.closed) DataNeedsSessionStore.SetState(current.Errors == 0 ? SessionState.QuestionActive
                : current.Errors == 1 ? SessionState.SupportHint : SessionState.SupportGuided);
            DataNeedsSessionStore.Log("question_shown", "interaction", current.question_id);
            DataNeedsSessionStore.Save();
            questionShownTime = Time.realtimeSinceStartup;

            int total = session.quiz.Count;
            page.NewProgress($"Questão {current.position} de {total}", current.position, total, Leave, "Até 80 pontos");
            var c = page.Content;
            c.GetComponent<VerticalLayoutGroup>().spacing = 30;

            DNUI.Field(c, "Situação", currentQ.scenario + " <b>" + currentQ.statement + "</b>", DNUI.FBody, 12);

            optionViews.Clear();
            foreach (var id in current.option_order)
            {
                var opt = currentQ.FindOption(id);
                if (opt == null) continue;
                var v = BuildOption(c, id, opt.text);
                string captured = id;
                v.button.onClick.AddListener(() => SelectOption(captured));
                optionViews.Add(v);
            }

            var note = DNUI.MascotNote(c, DNUI.Surface, "Apoio do mascote", mod.quizTexts.supportIdle,
                out supportTitle, out supportText, "Support");
            supportCard = note.GetComponent<Image>();
            supportPointsPill = DNUI.PillRow(supportText.transform.parent, "", DNUI.White, DNUI.GreenText);
            supportPoints = supportPointsPill.GetComponentInChildren<TextMeshProUGUI>();

            confirmButton = DNUI.Btn(page.Footer, "Confirmar resposta", DNUI.ButtonStyle.Primary, OnConfirm);
            RefreshQuestion();
            page.ScrollTop();
        }

        void SelectOption(string id)
        {
            if (busy || current.closed || current.WasTried(id)) return;
            selectedOption = id;
            RefreshQuestion();
        }

        void RefreshQuestion()
        {
            int errors = current.Errors;
            int available = DataNeedsScoring.PointsAvailable(cfg, errors);
            if (page.HeaderPill != null) page.HeaderPill.text = "Até " + (current.closed ? current.points : available) + " pontos";

            foreach (var v in optionViews)
            {
                int attemptNo = current.attempts.FindIndex(a => a.option_id == v.id) + 1;
                bool tried = attemptNo > 0;
                bool isCorrect = v.id == currentQ.correct_option_id;
                if (current.closed && isCorrect) v.Set(OptState.Correct, current.answeredCorrectly ? "Correta" : "Resposta correta");
                else if (tried) v.Set(OptState.Wrong, "Tentativa " + attemptNo);
                else v.Set(v.id == selectedOption ? OptState.Selected : OptState.Idle, null);
                v.button.interactable = !current.closed && !tried;
            }

            // Apoio do mascote conforme o número de erros (nunca pela Data Need)
            bool showPoints = false;
            if (current.closed)
            {
                if (current.answeredCorrectly)
                {
                    string conf = currentQ.confirmation ?? "";
                    if (conf.StartsWith("Correto.")) conf = conf.Substring("Correto.".Length).TrimStart();
                    supportTitle.text = "Correto.";
                    supportText.text = conf;
                    supportCard.color = DNUI.GreenLight;
                    supportPoints.color = DNUI.GreenText;
                }
                else
                {
                    supportTitle.text = mod.quizTexts.afterError3;
                    supportText.text = currentQ.explanation;
                    supportCard.color = DNUI.Surface;
                    supportPoints.color = DNUI.BlueDark;
                }
                supportPoints.text = "+" + current.points + " pontos";
                showPoints = true;
                bool lastQ = session.currentQuestion >= session.quiz.Count - 1;
                DNUI.SetLabel(confirmButton, lastQ ? "Ver resultado" : "Próxima questão");
                confirmButton.interactable = true;
            }
            else
            {
                if (errors == 0) { supportTitle.text = "Apoio do mascote"; supportText.text = mod.quizTexts.supportIdle; }
                else if (errors == 1) { supportTitle.text = mod.quizTexts.afterError1; supportText.text = currentQ.hint; }
                else { supportTitle.text = mod.quizTexts.afterError2; supportText.text = currentQ.guided_question; }
                supportCard.color = errors == 0 ? DNUI.Surface : DNUI.YellowLight;
                DNUI.SetLabel(confirmButton, "Confirmar resposta");
                confirmButton.interactable = selectedOption != null && !busy;
            }
            supportTitle.gameObject.SetActive(true);
            supportPointsPill.transform.parent.gameObject.SetActive(showPoints);
            LayoutRebuilder.ForceRebuildLayoutImmediate(page.Content);
        }

        void OnConfirm()
        {
            if (current.closed) { NextQuestion(); return; }
            if (busy || selectedOption == null || current.WasTried(selectedOption)) return;
            busy = true; // evita duplo envio
            confirmButton.interactable = false;

            CloseSupportTimer();
            bool correct = selectedOption == currentQ.correct_option_id; // corrige sempre pelo option_id
            current.attempts.Add(new AttemptRecord
            {
                option_id = selectedOption, correct = correct, at = DataNeedsSessionStore.Now(),
                seconds = Time.realtimeSinceStartup - questionShownTime,
            });
            questionShownTime = Time.realtimeSinceStartup;
            int attempt = current.attempts.Count;
            DataNeedsSessionStore.Log("quiz_attempt", "interaction", $"{current.question_id}:{selectedOption}:{(correct ? "ok" : "erro")}");

            if (correct)
            {
                current.closed = true;
                current.answeredCorrectly = true;
                current.points = DataNeedsScoring.QuizPoints(cfg, attempt, true);
                AddSupport("confirmation");
                DataNeedsSessionStore.SetState(SessionState.QuestionClosed);
            }
            else if (current.Errors >= cfg.maxErrors)
            {
                current.closed = true;
                current.points = DataNeedsScoring.QuizPoints(cfg, attempt, false);
                AddSupport("explanation");
                DataNeedsSessionStore.SetState(SessionState.QuestionClosed);
            }
            else
            {
                AddSupport(current.Errors == 1 ? "hint" : "guided_question");
                DataNeedsSessionStore.SetState(current.Errors == 1 ? SessionState.SupportHint : SessionState.SupportGuided);
            }
            selectedOption = null;
            DataNeedsSessionStore.Save();
            busy = false;
            RefreshQuestion();
        }

        void AddSupport(string type)
        {
            current.supports.Add(new SupportRecord { type = type, shownAt = DataNeedsSessionStore.Now() });
            supportShownTime = Time.realtimeSinceStartup;
            DataNeedsSessionStore.Log("support_shown", "interaction", current.question_id + ":" + type);
        }

        void CloseSupportTimer()
        {
            if (current == null || current.supports.Count == 0 || supportShownTime <= 0f) return;
            current.supports[current.supports.Count - 1].seconds += Time.realtimeSinceStartup - supportShownTime;
            supportShownTime = 0f;
        }

        void NextQuestion()
        {
            CloseSupportTimer();
            session.currentQuestion++;
            DataNeedsSessionStore.Save();
            ShowQuestion();
        }

        void FinishQuiz()
        {
            DataNeedsSessionStore.SetState(SessionState.QuizCompleted);
            DataNeedsSessionStore.Complete();
            ShowFinalResult();
        }

        // ================================================================ 4.1 resultado final

        void ShowFinalResult()
        {
            if (session.status != SessionStatus.Completed) DataNeedsSessionStore.Complete();
            DataNeedsSessionStore.SetState(SessionState.ResultReview);
            DataNeedsSessionStore.Save();
            page.NewPlain(true);
            var c = page.Content;
            DNPage.Title(c, "Resultado final", DNUI.FH1);

            var trophy = DataNeedsTheme.Get()?.trophy;
            if (trophy != null)
            {
                var r = DNUI.Row(c, 0, TextAnchor.MiddleCenter, "TrophyRow");
                var img = DNUI.Picture(r, "Trophy", trophy);
                DNUI.Size(img, 450, 450, 0, 450);
            }
            var score = DNUI.Column(c, 6, -1, "Score");
            var num = DNUI.Label(score, DataNeedsScoring.Display(session.total).ToString(), 132, DNUI.Text, true, TextAlignmentOptions.Center);
            num.enableWordWrapping = false;
            DNUI.Label(score, "de " + (cfg.conversationWeight + cfg.quizWeight) + " pontos", DNUI.FText, DNUI.TextGray, false, TextAlignmentOptions.Center);
            DNUI.Label(c, mod.quizTexts.finalLine, DNUI.FText, DNUI.Text, false, TextAlignmentOptions.Center);

            ScoreBox(c, "Conversa", session.conversationNorm, cfg.conversationWeight,
                $"{session.completeCount} completas · {session.partialCount} parciais · {session.weakCount} fracas");

            int first = session.quiz.Count(q => q.answeredCorrectly && q.attempts.Count == 1);
            int hint = session.quiz.Count(q => q.answeredCorrectly && q.attempts.Count == 2);
            int guided = session.quiz.Count(q => q.answeredCorrectly && q.attempts.Count == 3);
            int expl = session.quiz.Count(q => q.closed && !q.answeredCorrectly);
            var parts = new List<string> { first + " de primeira" };
            if (hint > 0) parts.Add(hint + " com dica");
            if (guided > 0) parts.Add(guided + " com pergunta guiada");
            if (expl > 0) parts.Add(expl + " com explicação");
            ScoreBox(c, "Quiz", session.quizNorm, cfg.quizWeight, string.Join(" · ", parts));

            DNUI.Btn(page.Footer, "Voltar para missões", DNUI.ButtonStyle.Primary, () =>
            {
                DataNeedsSessionStore.SetState(SessionState.SessionCompleted);
                DataNeedsSessionStore.Save();
                SceneManager.LoadScene("MissionScene");
            });
            DNUI.Btn(page.Footer, "Revisar quiz", DNUI.ButtonStyle.Secondary, () => ShowQuizReview(0));
            page.ScrollTop();
        }

        static void ScoreBox(Transform c, string label, double value, int max, string detail)
        {
            var box = DNUI.Card(c, DNUI.Surface, 42, 36, 24, label);
            var head = DNUI.Row(box, 12, TextAnchor.LowerLeft, "Head");
            var l = DNUI.Label(head, label, DNUI.FText, DNUI.Text, true);
            DNUI.Size(l, -1, -1, 1);
            var v = DNUI.Label(head, $"<size=54><b><color=#388AF8>{DataNeedsScoring.Display(value)}</color></b></size> / {max}", DNUI.FText, DNUI.Text, false, TextAlignmentOptions.Right);
            v.enableWordWrapping = false;
            DNUI.Bar(box, (float)(value / Mathf.Max(1, max)), DNUI.Blue, DNUI.White, 24);
            DNUI.Label(box, detail, DNUI.FCap, DNUI.TextGray);
        }

        // ================================================================ 4.2 revisão do quiz

        float quizReviewShown;
        int quizReviewIndex = -1;

        void CloseQuizReviewTimer()
        {
            if (quizReviewIndex < 0 || quizReviewIndex >= session.quiz.Count || quizReviewShown <= 0f) return;
            session.quiz[quizReviewIndex].reviewSeconds += Time.realtimeSinceStartup - quizReviewShown;
            quizReviewShown = 0f;
        }

        void BackToResult()
        {
            CloseQuizReviewTimer();
            DataNeedsSessionStore.Save();
            ShowFinalResult();
        }

        void ShowQuizReview(int i)
        {
            CloseQuizReviewTimer();
            if (session.quiz.Count == 0) { ShowFinalResult(); return; }
            quizReviewIndex = i;
            quizReviewShown = Time.realtimeSinceStartup;
            var rec = session.quiz[i];
            var q = bank.Find(rec.question_id);
            DataNeedsSessionStore.Log("quiz_review", "interaction", rec.question_id);
            page.NewBack("Voltar para o resultado", BackToResult, false, 684);
            var c = page.Content;
            c.GetComponent<VerticalLayoutGroup>().spacing = 30;
            var head = DNUI.Column(c, 6, -1, "Head");
            DNPage.Title(head, "Revisão do quiz");
            DNUI.Label(head, $"Questão {i + 1} de {session.quiz.Count}", DNUI.FCap, DNUI.TextGray);

            if (q == null) { DNUI.Label(c, "Questão não encontrada no banco.", DNUI.FText, DNUI.RedText); }
            else
            {
                DNUI.Label(c, q.scenario + " <b>" + q.statement + "</b>", DNUI.FText, DNUI.Text);
                foreach (var id in rec.option_order)
                {
                    var opt = q.FindOption(id);
                    if (opt == null) continue;
                    int attemptNo = rec.attempts.FindIndex(a => a.option_id == id) + 1;
                    bool isCorrect = id == q.correct_option_id;
                    var v = BuildOption(c, id, opt.text);
                    v.button.enabled = false;
                    if (isCorrect) v.Set(OptState.Correct, attemptNo > 0 ? $"Correta · sua {attemptNo}ª tentativa" : "Correta");
                    else if (attemptNo > 0) v.Set(OptState.Wrong, $"Sua {attemptNo}ª tentativa");
                    else v.Set(OptState.Idle, null);
                }
                string support = rec.answeredCorrectly
                    ? (rec.attempts.Count == 1 ? "nenhum" : rec.attempts.Count == 2 ? "dica" : "dica e pergunta guiada")
                    : "dica, pergunta guiada e explicação";
                // Faixa do apoio com a largura do card: o texto quebra em duas linhas em vez de passar da borda
                var supportBox = DNUI.Card(c, DNUI.YellowLight, 48, 30, 0, "Support");
                DNUI.Label(supportBox, "Apoio recebido: " + support, DNUI.FCap, DNUI.YellowText, true);
                var pills = DNUI.Node("Pills", c);
                pills.gameObject.AddComponent<DNFlowLayout>().spacing = 24;
                DNUI.Pill(pills, DNUI.Pts(rec.points), DNUI.BlueLight, DNUI.BlueDark);
                var ex = DNUI.Card(c, DNUI.BlueLight, 36, 36, 6, "Explanation");
                DNUI.Label(ex, "Explicação", DNUI.FSmall, DNUI.Text, true);
                DNUI.Label(ex, q.explanation, DNUI.FSmall, DNUI.Text);
            }
            var nav = DNUI.Row(page.Footer, 30, TextAnchor.MiddleCenter, "Nav");
            var prev = DNUI.Btn(nav, "Anterior", DNUI.ButtonStyle.Secondary, () => ShowQuizReview(i - 1));
            prev.interactable = i > 0;
            DNUI.Size(prev, -1, DNUI.BtnH, 1, DNUI.BtnH);
            bool last = i == session.quiz.Count - 1;
            var next = DNUI.Btn(nav, last ? "Voltar ao resultado" : "Próxima", DNUI.ButtonStyle.Primary, () =>
            {
                if (last) BackToResult();
                else ShowQuizReview(i + 1);
            }, DNUI.BtnH, "Next", last ? null : "arrow-right");
            DNUI.Size(next, -1, DNUI.BtnH, 1, DNUI.BtnH);
            page.ScrollTop();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) { DataNeedsSessionStore.Log("app_paused", "technical", ""); DataNeedsSessionStore.Save(); }
            else DataNeedsSessionStore.Log("app_resumed", "technical", "");
        }
    }
}
