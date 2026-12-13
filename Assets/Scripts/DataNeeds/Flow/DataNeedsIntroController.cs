using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Cena DataNeedsIntroScene: detalhes da missão (1.2), retomada de sessão e as 4 telas de introdução
    /// em estilo RPG (1.3 convocação, 1.4 participantes, 1.5 níveis, 1.6 dinâmica). Não mostra nenhuma
    /// pergunta real da reunião.
    /// </summary>
    public class DataNeedsIntroController : MonoBehaviour
    {
        public const string SceneName = "DataNeedsIntroScene";

        ModuleDefinition mod;
        DNPage page;
        bool codeReady;
        int step;

        async void Start()
        {
            DataNeedsContentLoader.EnsureLoaded();
            mod = DataNeedsContentLoader.Module;
            page = new DNPage("DataNeedsIntroCanvas");
            if (mod == null)
            {
                page.NewBack("Voltar", BackToMissions, true);
                DNUI.Label(page.Content, "Não foi possível carregar o conteúdo da missão.", DNUI.FText, DNUI.RedText);
                return;
            }
            ShowDetails();
            await ParticipantCode.EnsureAsync(PlayerPrefs.GetString("CurrentPlayer", ""));
            codeReady = true;
        }

        void BackToMissions() => SceneManager.LoadScene("MissionScene");

        // ---------- 1.2 detalhes ----------

        void ShowDetails()
        {
            var d = mod.details;
            page.NewBack("Voltar", BackToMissions, true);
            var c = page.Content;
            c.GetComponent<VerticalLayoutGroup>().spacing = 42;

            var head = DNUI.Column(c, 0, -1, "Head");
            DNUI.Label(head, d.missionLabel, DNUI.FCap, DNUI.TextGray);
            DNPage.Title(head, d.title, DNUI.FH1);

            // Mesma imagem do card da Missão 2 (como na tela de briefing do Model Needs)
            var imgRow = DNUI.Row(c, 0, TextAnchor.MiddleCenter, "ImageRow");
            var img = DNUI.Picture(imgRow, "MissionImage", DataNeedsTheme.Get()?.missionImage);
            DNUI.Size(img, 570, 570, 0, 570);

            DNUI.Field(c, d.scenarioTitle, d.scenario, DNUI.FBody, 12);

            var chips = DNUI.Node("Chips", c);
            var flow = chips.gameObject.AddComponent<DNFlowLayout>();
            flow.spacing = 24;
            foreach (var chip in d.chips) DNUI.Pill(chips, chip, DNUI.BlueLight, DNUI.BlueDark);

            DNUI.Btn(page.Footer, d.startButton, DNUI.ButtonStyle.Yellow, OnStartMission);
            page.ScrollTop();
        }

        async void OnStartMission()
        {
            if (!codeReady)
            {
                // espera o código anônimo (no máximo alguns segundos; sem internet usa o código local)
                await ParticipantCode.EnsureAsync(PlayerPrefs.GetString("CurrentPlayer", ""));
                codeReady = true;
            }
            var saved = DataNeedsSessionStore.LoadInProgress();
            if (saved != null)
            {
                page.Popup("Retomar a missão?",
                    "Você tem uma missão Data Needs em andamento neste aparelho. Quer continuar de onde parou?",
                    "Retomar", () => ResumeSession(saved),
                    "Começar de novo", StartFresh);
                return;
            }
            StartFresh();
        }

        void ResumeSession(DataNeedsSession s)
        {
            DataNeedsSessionStore.Resume(s);
            if (!s.MeetingDone && s.state != SessionState.Intro)
                SceneManager.LoadScene(DataNeedsMeetingController.SceneName);
            else if (s.MeetingDone)
                SceneManager.LoadScene(DataNeedsQuizController.SceneName);
            else
                ShowStep(0);
        }

        void StartFresh()
        {
            DataNeedsSessionStore.StartNew();
            ShowStep(0);
        }

        void AskLeave()
        {
            page.Popup("Sair da missão?", "Seu progresso fica salvo neste aparelho e você poderá retomar depois.",
                "Sair", () => { DataNeedsSessionStore.Save(); BackToMissions(); }, "Continuar", null);
        }

        // ---------- 1.3 a 1.6 introdução ----------

        void ShowStep(int i)
        {
            step = i;
            var steps = mod.introSteps;
            if (i >= steps.Count)
            {
                StopStepAudio();
                DataNeedsSessionStore.SetState(SessionState.MeetingOpening);
                DataNeedsSessionStore.Log("intro_completed", "interaction", "");
                DataNeedsSessionStore.Save();
                SceneManager.LoadScene(DataNeedsMeetingController.SceneName);
                return;
            }
            var s = steps[i];
            DataNeedsSessionStore.Log("intro_step", "interaction", s.id);
            PlayStepAudio(s);
            page.NewHero(s.tag, s.title, $"Introdução · {i + 1} de {steps.Count}", i + 1, steps.Count, AskLeave);
            var c = page.Content;

            switch (s.layout)
            {
                case "participants": BuildParticipants(c, s); break;
                case "levels": BuildLevels(c, s); break;
                case "rules": BuildRules(c, s); break;
                default: BuildLines(c, s); break;
            }
            if (!string.IsNullOrEmpty(s.note))
            {
                if (s.layout == "levels")
                {
                    // Exemplo em quadro com borda azul-clara
                    var ex = DNUI.BorderCard(c, DNUI.BlueBorder, DNUI.White, 36, 30, 0, "Example");
                    DNUI.Label(ex, s.note, DNUI.FCap + 1.5f, DNUI.Text);
                }
                else DNUI.Label(c, s.note, DNUI.FSmall, DNUI.TextGray);
            }

            bool last = i == steps.Count - 1;
            var footer = page.Footer;
            string label = string.IsNullOrEmpty(s.buttonLabel) ? "Continuar" : s.buttonLabel;
            DNUI.Btn(footer, label, last ? DNUI.ButtonStyle.Yellow : DNUI.ButtonStyle.Primary,
                () => ShowStep(step + 1), DNUI.BtnH, "Next", last ? null : "arrow-right");
            page.ScrollTop();
        }

        // ---------- voz do mascote (Resources/DataNeeds/Audio/intro_<id>_<n>.mp3, gerados por Tools/gerar_audios.ps1) ----------
        // As falas de cada tela tocam em sequência. Respeita o som geral desligado na reunião (mesma escolha salva).

        AudioSource voice;
        Coroutine voiceRoutine;

        void PlayStepAudio(IntroStep s)
        {
            StopStepAudio();
            if (PlayerPrefs.GetInt("DataNeedsAudioMuted", 0) == 1 || s.lines == null || s.lines.Count == 0) return;
            if (voice == null)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
            }
            voiceRoutine = StartCoroutine(PlaySequence(s));
        }

        IEnumerator PlaySequence(IntroStep s)
        {
            for (int n = 0; n < s.lines.Count; n++)
            {
                var clip = Resources.Load<AudioClip>("DataNeeds/Audio/intro_" + s.id + "_" + n);
                if (clip == null) continue;
                voice.clip = clip;
                voice.Play();
                yield return new WaitWhile(() => voice != null && voice.isPlaying);
                yield return new WaitForSeconds(0.25f);
            }
            voiceRoutine = null;
        }

        void StopStepAudio()
        {
            if (voiceRoutine != null) StopCoroutine(voiceRoutine);
            voiceRoutine = null;
            if (voice != null) voice.Stop();
        }

        void BuildLines(RectTransform c, IntroStep s)
        {
            foreach (var l in s.lines)
            {
                if (l.style == "highlight")
                {
                    var box = DNUI.Card(c, DNUI.YellowLight, 36, 36, 0, "Highlight");
                    DNUI.Label(box, l.text, DNUI.FText, DNUI.Text);
                }
                else DNUI.Label(c, l.text, DNUI.FBody, DNUI.Text);
            }
        }

        void BuildParticipants(RectTransform c, IntroStep s)
        {
            var theme = DataNeedsTheme.Get();
            foreach (var card in s.cards)
            {
                var row = DNUI.Row(c, 30, TextAnchor.UpperLeft, "Participant_" + card.id);
                Sprite avatar = card.id == "marina" ? theme?.avatarMarina : theme?.avatarCliente;
                var circle = DNUI.Box(row, "AvatarBg", DNUI.BlueLight, 78);
                DNUI.Size(circle, 156, 156, 0, 156);
                circle.GetComponent<LayoutElement>().minWidth = 156;
                var img = DNUI.Picture(circle.transform, "Avatar", avatar);
                DNUI.Stretch(img.rectTransform, 6, 6, 6, 6);

                var col = DNUI.Column(row, 6);
                DNUI.Label(col, card.title, DNUI.FText, DNUI.Text, true);
                DNUI.Label(col, card.subtitle, DNUI.FCap, DNUI.TextGray);
                var bubble = DNUI.Card(col, DNUI.Surface, 42, 30, 0, "Bubble");
                bubble.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(30, 30, 24, 24);
                DNUI.Label(bubble, card.body, DNUI.FSmall, DNUI.Text);
            }
        }

        void BuildLevels(RectTransform c, IntroStep s)
        {
            foreach (var card in s.cards)
            {
                DNUI.QualityColors(card.id, out var bg, out var fg);
                var box = DNUI.Box(c, "Level_" + card.id, DNUI.Surface, 36);
                DNUI.HLayout(box.gameObject, 30, new RectOffset(30, 30, 30, 30), TextAnchor.UpperLeft);
                var left = DNUI.Column(box.transform, 12, 0, "Left");
                var le = DNUI.Size(left, 276, -1, 0);
                le.minWidth = 276;
                DNUI.PillRow(left, DNUI.QualityShort(card.id), bg, fg);
                var pts = DNUI.Label(left, card.subtitle, DNUI.FCap, DNUI.Text, true);
                pts.margin = new Vector4(12, 0, 0, 0);
                var body = DNUI.Label(box.transform, card.body, DNUI.FCap + 1.5f, DNUI.Text);
                DNUI.Size(body, -1, -1, 1);
            }
        }

        void BuildRules(RectTransform c, IntroStep s)
        {
            string[] fallback = { "chat", "list", "lock", "eye" };
            int n = 0;
            foreach (var l in s.lines)
            {
                var row = DNUI.Row(c, 36, TextAnchor.MiddleLeft, "Rule");
                DNUI.IconTile(row, string.IsNullOrEmpty(l.icon) ? fallback[Mathf.Min(n, fallback.Length - 1)] : l.icon, 108);
                var t = DNUI.Label(row, l.text, DNUI.FText, DNUI.Text);
                DNUI.Size(t, -1, -1, 1);
                n++;
            }
        }
    }
}
