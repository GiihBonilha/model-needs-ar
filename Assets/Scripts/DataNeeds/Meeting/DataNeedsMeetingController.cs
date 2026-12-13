using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Reunião do Data Needs na cena ARScene_DataNeeds: abertura, 7 momentos (contexto, 3 perguntas
    /// embaralhadas, confirmação, resposta) e encerramento. Sem feedback, pontos ou combo durante a reunião.
    /// É criado sozinho pelo DataNeedsBootstrap quando a cena abre; não precisa arrastar nada na cena.
    /// O cenário 3D (ARSceneRoot posicionado pelo ARImageController no marcador) continua como está.
    /// </summary>
    public class DataNeedsMeetingController : MonoBehaviour
    {
        public const string SceneName = "ARScene_DataNeeds";

        ModuleDefinition mod;
        DataNeedsConfig cfg;
        DataNeedsSession session;

        // cena 3D
        GameObject arRoot;
        readonly Dictionary<string, Animator> animators = new Dictionary<string, Animator>();
        readonly Dictionary<string, Transform> characterRoots = new Dictionary<string, Transform>();

        // UI
        RectTransform canvas, safe;
        Transform scanOverlay;               // imagem "aponte para o marcador" do Model Needs
        RectTransform scanCard;
        Button enterButton;
        TextMeshProUGUI enterHint;
        Image progressPill;
        TextMeshProUGUI progressText;
        RectTransform chatCard;
        // fala de quem perguntou (você), à direita
        RectTransform askedBlock;
        TextMeshProUGUI askedText;
        // fala do stakeholder/mascote, à esquerda com avatar
        RectTransform speakerBlock;
        Image speakerAvatar;
        TextMeshProUGUI speakerText, lineText;
        RectTransform navRow, dotsRow;
        Button backButton, continueButton;
        RectTransform mascotRoot;
        Image mascotGlow;
        RectTransform optionsSheet;
        readonly List<Button> optionButtons = new List<Button>();
        Button confirmQuestionButton, replayButton;
        RectTransform popup;
        Button reviewButton;

        // estado da fala
        List<ScriptLine> playing;
        int lineIndex;
        int firstLine; // 1 quando o lote começa com a pergunta do aluno (fica fixa no topo do chat)
        Action onLinesDone;
        bool mascotSpeaking;

        // estado do momento
        int momentIndex;
        List<ElicitationOption> shownOptions;
        int selected = -1;
        float optionsShownTime;
        bool locked;

        void Start()
        {
            DataNeedsContentLoader.EnsureLoaded();
            mod = DataNeedsContentLoader.Module;
            cfg = DataNeedsContentLoader.Config;
#if UNITY_EDITOR
            // Play direto nesta cena (sem passar pela introdução): começa sempre uma reunião nova. Sem isso, a
            // sessão do teste anterior é retomada e, se ela já terminou, a reunião abre direto no encerramento.
            if (DataNeedsSessionStore.Current == null) DataNeedsSessionStore.StartNew();
#endif
            session = DataNeedsSessionStore.EnsureCurrent();
            if (mod == null) { Debug.LogError("[DataNeeds] Conteúdo não carregou; a reunião não pode começar."); return; }

            DisableLegacyMeeting();
            FindCharacters();
            BuildUI();
            StartCoroutine(WaitForPlacement());
        }

        // ---------------------------------------------------------------- cena

        void DisableLegacyMeeting()
        {
            // A cena é cópia do Model Needs: desliga o fluxo antigo (BuildMission/DialogueManager/QuestionManager).
            var legacy = FindObjectOfType<ARSceneController>();
            if (legacy != null) legacy.enabled = false;
            var combo = FindObjectOfType<ComboManager>();
            if (combo != null) combo.enabled = false;

            var arCanvas = GameObject.Find("ARCanvas");
            if (arCanvas != null)
            {
                // O ScanOverlay do Model Needs ("aponte para o marcador") continua: o ARImageController
                // esconde ele quando acha o marcador, e a reunião esconde ao entrar.
                foreach (string n in new[] { "DialoguePanel", "QuestionPanel", "FeedbackPanel", "ComboText",
                                             "StartMissionButton", "BotaoFechar", "PopupConfirmacaoSair" })
                {
                    var t = FindDeep(arCanvas.transform, n);
                    if (t != null) t.gameObject.SetActive(false);
                }
                scanOverlay = FindDeep(arCanvas.transform, "ScanOverlay");
            }
        }

        void FindCharacters()
        {
            var all = FindObjectsOfType<Transform>(true);
            var rootT = all.FirstOrDefault(t => t.name == "ARSceneRoot" && t.gameObject.scene == gameObject.scene);
            arRoot = rootT != null ? rootT.gameObject : null;
            if (arRoot == null)
            {
                Debug.LogWarning("[DataNeeds] ARSceneRoot não encontrado na cena.");
                return;
            }

            SetupLighting();

            // Mascote 3D antigo sai (o mascote agora é a imagem 2D da tela)
            var bot = FindDeep(arRoot.transform, "Bot_Model");
            if (bot != null) bot.gameObject.SetActive(false);

            foreach (var sp in arRoot.GetComponentsInChildren<DataNeedsSpeaker>(true))
                Register(sp.speakerId, sp.transform, sp.animator != null ? sp.animator : sp.GetComponentInChildren<Animator>(true));

            if (!characterRoots.ContainsKey("cliente"))
            {
                var g = FindByName(arRoot.transform, "Gerente");
                if (g != null) Register("cliente", g, g.GetComponentInChildren<Animator>(true));
            }
            if (!characterRoots.ContainsKey("marina"))
            {
                var m = FindByName(arRoot.transform, "Marina") ?? FindByName(arRoot.transform, "Cliente");
                if (m != null) Register("marina", m, m.GetComponentInChildren<Animator>(true));
            }
        }

        void Register(string id, Transform t, Animator a)
        {
            if (string.IsNullOrEmpty(id) || t == null) return;
            characterRoots[id] = t;
            if (a != null) animators[id] = a;
        }

        static Transform FindByName(Transform root, string part)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && t.name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0
                    && t.GetComponentInChildren<Animator>(true) != null && t.GetComponentInParent<DataNeedsSpeaker>() == null)
                    return t;
            return null;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void PlayTalking(string speaker)
        {
            if (!animators.TryGetValue(speaker, out var a) || a == null || !a.isActiveAndEnabled) return;
            if (a.runtimeAnimatorController == null) return;
            foreach (var p in a.parameters)
                if (p.name == "PlayTalking" && p.type == AnimatorControllerParameterType.Trigger)
                {
                    a.SetTrigger("PlayTalking");
                    return;
                }
        }

        static readonly int IdleState = Animator.StringToHash("SentadoIdle");
        static readonly int TalkingState = Animator.StringToHash("SentadoTalking");

        /// <summary>
        /// Interrompe a fala de quem não está com a palavra (todos, se exceptSpeaker for null) e volta
        /// suavemente para SentadoIdle. Sem isso, a animação seguiria até o fim depois de o aluno avançar.
        /// </summary>
        void StopTalking(string exceptSpeaker)
        {
            foreach (var pair in animators)
            {
                var a = pair.Value;
                if (pair.Key == exceptSpeaker || a == null || !a.isActiveAndEnabled || a.runtimeAnimatorController == null) continue;

                // Um trigger ainda não consumido faria o personagem voltar a falar depois
                foreach (var p in a.parameters)
                    if (p.name == "PlayTalking" && p.type == AnimatorControllerParameterType.Trigger) a.ResetTrigger("PlayTalking");

                if (!a.HasState(0, IdleState)) continue;
                // Em transição, vale o estado de destino: se já está voltando para o idle, não mexe
                var state = a.IsInTransition(0) ? a.GetNextAnimatorStateInfo(0) : a.GetCurrentAnimatorStateInfo(0);
                if (state.shortNameHash == TalkingState) a.CrossFadeInFixedTime(IdleState, 0.3f, 0);
            }
        }

        IEnumerator WaitForPlacement()
        {
            enterButton.interactable = false;
#if UNITY_EDITOR
            // No Editor não há câmera de RA: libera o botão para testar a reunião
            yield return new WaitForSeconds(0.5f);
            enterHint.text = "No Editor não há RA: toque para testar a reunião.";
            enterButton.interactable = true;
            yield break;
#else
            while (arRoot == null || !arRoot.activeInHierarchy) yield return null;
            enterHint.text = "Os participantes estão chegando…";
            float t = 0f;
            while (t < 20f)
            {
                var entradas = arRoot.GetComponentsInChildren<EntradaPersonagem>();
                if (entradas.All(e => !e.enabled || e.Terminou)) break;
                t += Time.deltaTime;
                yield return null;
            }
            enterHint.text = "Tudo pronto. Toque para começar.";
            enterButton.interactable = true;
#endif
        }

        // ---------------------------------------------------------------- UI (telas 2.1 a 2.6)

        void BuildUI()
        {
            canvas = DNUI.MakeCanvas("DataNeedsMeetingCanvas", 50);
            safe = DNUI.SafeArea(canvas);

            // "Momento X de 7" no topo, centralizado
            progressPill = DNUI.Pill(safe, "Reunião", new Color(1, 1, 1, 0.92f), DNUI.Text, DNUI.FCap, "ProgressPill");
            DNUI.Anchor(progressPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -54), Vector2.zero);
            progressPill.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(42, 42, 18, 18);
            progressText = progressPill.GetComponentInChildren<TextMeshProUGUI>();
            progressPill.gameObject.SetActive(false);

            // X branco no canto (sair da reunião)
            var close = DNUI.Box(safe, "CloseButton", new Color(1, 1, 1, 0.001f));
            DNUI.Anchor(close.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -30), new Vector2(132, 132));
            var x = DNUI.Icon(close.transform, "close", DNUI.White, 78);
            DNUI.Center(x.rectTransform, 78);
            var xShadow = x.gameObject.AddComponent<Shadow>();
            xShadow.effectColor = new Color(0, 0, 0, 0.35f);
            xShadow.effectDistance = new Vector2(0, -3);
            close.gameObject.AddComponent<Button>().onClick.AddListener(AskLeave);

            BuildScanCard();
            BuildChat();
            BuildOptionsSheet();
            BuildAudio();
            chatCard.gameObject.SetActive(false);
            mascotRoot.gameObject.SetActive(false);
            optionsSheet.gameObject.SetActive(false);
        }

        RectTransform BottomCard(string name, float spacing)
        {
            var card = DNUI.Card(safe, DNUI.White, 72, 48, spacing, name);
            card.anchorMin = new Vector2(0, 0);
            card.anchorMax = new Vector2(1, 0);
            card.pivot = new Vector2(0.5f, 0);
            card.anchoredPosition = new Vector2(0, 48);
            card.sizeDelta = new Vector2(-96, 0);
            DNUI.FitHeight(card.gameObject);
            return card;
        }

        void BuildScanCard()
        {
            // 2.1: a imagem de escanear é a do Model Needs (ScanOverlay); aqui só o aviso e o botão embaixo
            scanCard = DNUI.Node("ScanCard", safe);
            scanCard.anchorMin = new Vector2(0, 0);
            scanCard.anchorMax = new Vector2(1, 0);
            scanCard.pivot = new Vector2(0.5f, 0);
            scanCard.anchoredPosition = new Vector2(0, 48);
            scanCard.sizeDelta = new Vector2(-96, 0);
            DNUI.VLayout(scanCard.gameObject, 30);
            DNUI.FitHeight(scanCard.gameObject);
            enterHint = DNUI.Label(scanCard, "Procurando o marcador…", DNUI.FSmall, DNUI.White, true, TextAlignmentOptions.Center);
            var sh = enterHint.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.5f);
            sh.effectDistance = new Vector2(0, -3);
            enterButton = DNUI.Btn(scanCard, "Entrar na reunião", DNUI.ButtonStyle.Primary, OnEnterMeeting);
        }

        void BuildChat()
        {
            chatCard = BottomCard("ChatCard", 42);

            var header = DNUI.Row(chatCard, 24, TextAnchor.MiddleLeft, "Header");
            var title = DNPage.Title(header, "Chat da reunião");
            DNUI.Size(title, -1, -1, 1);
            DNUI.Size(header, -1, 120, -1, 120);

            // pergunta do aluno (balão azul à direita)
            askedBlock = DNUI.Node("Asked", chatCard);
            DNUI.VLayout(askedBlock.gameObject, 12, new RectOffset(150, 0, 0, 0), TextAnchor.UpperRight);
            askedBlock.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            DNUI.Label(askedBlock, "Você perguntou", DNUI.FCap, DNUI.TextGray, false, TextAlignmentOptions.Right);
            var askedBubble = DNUI.Card(askedBlock, DNUI.BlueLight, 42, 36, 0, "Bubble");
            askedBubble.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 30, 30);
            DNUI.Ring(askedBubble.GetComponent<Image>(), DNUI.BlueBorder, 42, 3);
            askedText = DNUI.Label(askedBubble, "", DNUI.FText, DNUI.Text);

            // fala atual (avatar + nome + balão cinza)
            speakerBlock = DNUI.Row(chatCard, 24, TextAnchor.UpperLeft, "Speaker");
            var avatarBg = DNUI.Box(speakerBlock, "AvatarBg", DNUI.BlueLight, 48);
            DNUI.Size(avatarBg, 96, 96, 0, 96);
            avatarBg.GetComponent<LayoutElement>().minWidth = 96;
            speakerAvatar = DNUI.Picture(avatarBg.transform, "Avatar", null);
            DNUI.Stretch(speakerAvatar.rectTransform, 4, 4, 4, 4);
            var col = DNUI.Column(speakerBlock, 12);
            speakerText = DNUI.Label(col, "Cliente", DNUI.FCap, DNUI.TextGray);
            var bubble = DNUI.Card(col, DNUI.Surface, 42, 36, 0, "Bubble");
            bubble.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 30, 30);
            lineText = DNUI.Label(bubble, "", DNUI.FText, DNUI.Text, false, TextAlignmentOptions.TopLeft, "LineText");

            // setas e bolinhas (mais espaço acima, para nada ficar cortado)
            navRow = DNUI.Row(chatCard, 24, TextAnchor.MiddleCenter, "Nav");
            DNUI.Size(navRow, -1, 120, -1, 120);
            backButton = DNUI.ArrowBtn(navRow, "arrow-left", false, OnBackLine, "BackButton");
            DNUI.Spacer(navRow);
            dotsRow = DNUI.Row(navRow, 18, TextAnchor.MiddleCenter, "Dots");
            DNUI.Spacer(navRow);
            continueButton = DNUI.ArrowBtn(navRow, "arrow-right", true, OnContinueLine, "ContinueButton");

            reviewButton = DNUI.Btn(chatCard, "Revisar resultado", DNUI.ButtonStyle.Yellow, GoToReview, DNUI.BtnH, "ReviewButton", "arrow-right");
            reviewButton.gameObject.SetActive(false);

            // Mascote 2D em pé sobre o cartão, à direita (brilho amarelo quando é ele quem fala)
            mascotRoot = DNUI.Node("Mascot2D", safe);
            DNUI.Anchor(mascotRoot, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-78, 560), new Vector2(276, 336));
            var shadow = DNUI.Box(mascotRoot, "Shadow", new Color(0, 0, 0, 0.3f), 18);
            DNUI.Anchor(shadow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 6), new Vector2(210, 36));
            mascotGlow = DNUI.Box(mascotRoot, "Glow", DNUI.Alpha(DNUI.Yellow, 0f), 27);
            DNUI.Anchor(mascotGlow.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 0), new Vector2(252, 54));
            mascotGlow.raycastTarget = false;
            var mascotImg = DNUI.Picture(mascotRoot, "MascotImage", DataNeedsTheme.Get()?.mascot);
            DNUI.Stretch(mascotImg.rectTransform);
        }

        void BuildOptionsSheet()
        {
            optionsSheet = BottomCard("OptionsSheet", 30);
            var header = DNUI.Row(optionsSheet, 24, TextAnchor.UpperLeft, "Header");
            var col = DNUI.Column(header, 12);
            DNPage.Title(col, "Sua pergunta");
            DNUI.Label(col, "Escolha a pergunta que pode trazer a informação mais útil.", DNUI.FSmall, DNUI.TextGray);
            replayButton = DNUI.IconButton(header, "repeat", ReplayContext, 120, "ReplayButton");

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var img = DNUI.Box(optionsSheet, "Option" + i, DNUI.Surface, 48);
                DNUI.HLayout(img.gameObject, 30, new RectOffset(36, 36, 36, 36), TextAnchor.UpperLeft);
                DNUI.Icon(img.transform, "radio-off", DNUI.TextMuted, 54, "Radio");
                var t = DNUI.Label(img.transform, "", DNUI.FText, DNUI.Text, false, TextAlignmentOptions.Left, "OptionText");
                DNUI.Size(t, -1, -1, 1);
                DNUI.Ring(img, DNUI.Transparent, 48, 6);
                var b = img.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => SelectOption(idx));
                optionButtons.Add(b);
            }
            confirmQuestionButton = DNUI.Btn(optionsSheet, "Confirmar pergunta", DNUI.ButtonStyle.Primary, AskConfirmQuestion);
            DNUI.Label(optionsSheet, "A classificação e os pontos aparecem só no fim da reunião.", DNUI.FCap, DNUI.TextGray, false, TextAlignmentOptions.Center);
        }

        // ---------------------------------------------------------------- falas

        void PlayLines(List<ScriptLine> lines, Action onDone)
        {
            playing = lines ?? new List<ScriptLine>();
            // A pergunta do aluno fica fixa no topo do chat enquanto o stakeholder responde (tela 2.5)
            firstLine = playing.Count > 1 && playing[0].speaker == "participante" ? 1 : 0;
            lineIndex = firstLine;
            onLinesDone = onDone;
            optionsSheet.gameObject.SetActive(false);
            chatCard.gameObject.SetActive(true);
            mascotRoot.gameObject.SetActive(true);
            reviewButton.gameObject.SetActive(false);
            navRow.gameObject.SetActive(true);

            askedBlock.gameObject.SetActive(firstLine == 1);
            if (firstLine == 1) askedText.text = playing[0].text;

            DNUI.Clear(dotsRow);
            for (int i = firstLine; i < playing.Count; i++)
            {
                var d = DNUI.Box(dotsRow, "Dot", DNUI.BlueBorder, 12);
                DNUI.Size(d, 24, 24, 0, 24);
                d.GetComponent<LayoutElement>().minWidth = 24;
            }
            dotsRow.gameObject.SetActive(playing.Count - firstLine > 1);
            ShowLine();
        }

        void ShowLine()
        {
            if (lineIndex >= playing.Count)
            {
                var cb = onLinesDone;
                onLinesDone = null;
                cb?.Invoke();
                return;
            }
            var line = playing[lineIndex];
            var theme = DataNeedsTheme.Get();
            speakerText.text = mod.SpeakerName(line.speaker);
            Sprite avatar = null;
            switch (line.speaker)
            {
                case "marina": avatar = theme?.avatarMarina; break;
                case "mascote": avatar = theme?.mascot; break;
                case "cliente": avatar = theme?.avatarCliente; break;
            }
            speakerAvatar.sprite = avatar;
            speakerAvatar.color = avatar != null ? Color.white : DNUI.Transparent;
            lineText.text = line.text;
            lineText.fontStyle = line.speaker == "participante" ? FontStyles.Italic : FontStyles.Normal;
            mascotSpeaking = line.speaker == "mascote";

            int dot = 0;
            foreach (Transform d in dotsRow)
            {
                if (!d.gameObject.activeSelf) continue;
                d.GetComponent<Image>().color = dot == lineIndex - firstLine ? DNUI.Blue : DNUI.BlueBorder;
                dot++;
            }
            backButton.interactable = lineIndex > firstLine;
            DataNeedsSessionStore.Log("line_shown", "interaction", line.speaker);
            StopTalking(line.speaker);
            PlayTalking(line.speaker);
            PlayLineAudio(line, false);
            LayoutRebuilder.ForceRebuildLayoutImmediate(chatCard);
        }

        // ---------------------------------------------------------------- áudio das falas

        const string MutedPref = "DataNeedsAudioMuted";
        AudioSource voice;
        bool muted;
        Image muteIcon;
        Button audioReplayButton;
        ScriptLine currentLine;
        readonly Dictionary<ScriptLine, string> lineKeys = new Dictionary<ScriptLine, string>();

        /// <summary>
        /// Cada fala toca sozinha quando aparece (Resources/DataNeeds/Audio/&lt;chave&gt;.mp3, gerados por
        /// Tools/gerar_audios.ps1). O botão de som no topo deixa todas as falas mudas até ser ligado de novo, e a
        /// escolha fica salva no aparelho. O botão de repetir no chat toca a fala atual mesmo com o som desligado.
        /// As chaves seguem a posição da fala no roteiro, igual ao script: abertura_0, DN-M1_contexto_0, DN-M1-A_0...
        /// </summary>
        void BuildAudio()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            muted = PlayerPrefs.GetInt(MutedPref, 0) == 1;

            void Map(string prefix, List<ScriptLine> lines)
            {
                if (lines == null) return;
                for (int i = 0; i < lines.Count; i++)
                    if (lines[i] != null) lineKeys[lines[i]] = prefix + "_" + i;
            }
            Map("abertura", mod.meetingOpening);
            foreach (var m in mod.moments)
            {
                Map(m.momentId + "_contexto", m.contextLines);
                foreach (var o in m.options) Map(o.optionId, o.responseLines);
            }
            Map("encerramento", mod.meetingClosing);

            // Som geral: canto de cima à esquerda, espelhando o X
            var btn = DNUI.Box(safe, "MuteButton", new Color(1, 1, 1, 0.001f));
            DNUI.Anchor(btn.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -30), new Vector2(132, 132));
            muteIcon = DNUI.Icon(btn.transform, muted ? "volume-off" : "volume", DNUI.White, 78);
            DNUI.Center(muteIcon.rectTransform, 78);
            var sh = muteIcon.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.35f);
            sh.effectDistance = new Vector2(0, -3);
            btn.gameObject.AddComponent<Button>().onClick.AddListener(ToggleMute);

            // Repetir a fala: bolinha azul-clara ao lado do título do chat
            var header = chatCard.Find("Header");
            audioReplayButton = DNUI.IconButton(header != null ? header : chatCard, "repeat", () =>
            {
                if (currentLine == null) return;
                DataNeedsSessionStore.Log("audio_replayed", "interaction", LineKey(currentLine) ?? "");
                PlayLineAudio(currentLine, true);
            }, 120, "AudioReplayButton");
            audioReplayButton.gameObject.SetActive(false);
        }

        string LineKey(ScriptLine line) => line != null && lineKeys.TryGetValue(line, out var k) ? k : null;

        AudioClip LineClip(ScriptLine line)
        {
            string key = LineKey(line);
            return key != null ? Resources.Load<AudioClip>("DataNeeds/Audio/" + key) : null;
        }

        void PlayLineAudio(ScriptLine line, bool evenIfMuted)
        {
            if (voice == null) return;
            voice.Stop();
            currentLine = line;
            var clip = LineClip(line);
            if (audioReplayButton != null) audioReplayButton.gameObject.SetActive(clip != null);
            if (clip == null || (muted && !evenIfMuted)) return;
            voice.clip = clip;
            voice.Play();
        }

        void StopVoice()
        {
            if (voice != null) voice.Stop();
            currentLine = null;
            if (audioReplayButton != null) audioReplayButton.gameObject.SetActive(false);
        }

        void ToggleMute()
        {
            muted = !muted;
            PlayerPrefs.SetInt(MutedPref, muted ? 1 : 0);
            PlayerPrefs.Save();
            muteIcon.sprite = DNUI.IconSprite(muted ? "volume-off" : "volume");
            DataNeedsSessionStore.Log(muted ? "audio_muted" : "audio_unmuted", "interaction", "");
            if (muted) voice.Stop();
            else if (currentLine != null && chatCard.gameObject.activeSelf && !voice.isPlaying) PlayLineAudio(currentLine, false);
        }

        void OnContinueLine() { lineIndex++; ShowLine(); }

        void OnBackLine()
        {
            if (lineIndex <= firstLine) return;
            lineIndex--;
            ShowLine();
        }

        // ---------------------------------------------------------------- luz

        Light keyLight;
        static readonly Quaternion KeyLightLocal = Quaternion.Euler(45f, 0f, 0f);

        /// <summary>
        /// A luz da cena (copiada do Model Needs) ilumina as costas da Cliente e da Marina, e a cena não tem luz
        /// ambiente gerada: no celular a frente deles ficava preta. Aqui o ambiente vira um cinza fixo (nada fica
        /// preto) e a luz principal passa a vir do lado do aluno, de cima, acompanhando o giro do marcador.
        /// </summary>
        void SetupLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.58f);
            RenderSettings.ambientIntensity = 1f;

            keyLight = FindObjectsOfType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (keyLight == null)
            {
                keyLight = new GameObject("DataNeedsKeyLight").AddComponent<Light>();
                keyLight.type = LightType.Directional;
            }
            keyLight.intensity = 0.9f;
            keyLight.shadows = LightShadows.None;
            AlignKeyLight();
        }

        void AlignKeyLight()
        {
            if (keyLight == null) return;
            // Local do ARSceneRoot: aponta para +Z (para o fundo da sala) e para baixo, iluminando quem olha para o aluno
            keyLight.transform.rotation = (arRoot != null ? arRoot.transform.rotation : Quaternion.identity) * KeyLightLocal;
        }

        void LateUpdate() => AlignKeyLight();

        void Update()
        {
            if (mascotGlow == null) return;
            // mascote "em pé" sobre o cartão aberto (chat ou perguntas)
            var host = chatCard.gameObject.activeSelf ? chatCard : optionsSheet.gameObject.activeSelf ? optionsSheet : null;
            mascotRoot.gameObject.SetActive(host != null && (popup == null));
            if (host != null)
                mascotRoot.anchoredPosition = new Vector2(-78, host.anchoredPosition.y + host.rect.height - 24);
            float target = mascotSpeaking && chatCard.gameObject.activeSelf ? 0.45f + 0.15f * Mathf.Sin(Time.time * 4f) : 0f;
            var c = mascotGlow.color;
            c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 2f);
            mascotGlow.color = c;
        }

        // ---------------------------------------------------------------- fluxo

        void OnEnterMeeting()
        {
            scanCard.gameObject.SetActive(false);
            if (scanOverlay != null) scanOverlay.gameObject.SetActive(false);
            progressPill.gameObject.SetActive(true);
            DataNeedsSessionStore.Log("meeting_entered", "interaction", "");

            momentIndex = FirstOpenMoment();
            if (momentIndex >= mod.moments.Count)
            {
                Closing();
                return;
            }
            if (momentIndex == 0 && session.state != SessionState.MomentActive)
            {
                SetProgress("Reunião");
                DataNeedsSessionStore.SetState(SessionState.MeetingOpening);
                DataNeedsSessionStore.Save();
                PlayLines(mod.meetingOpening, () => StartMoment(0));
            }
            else
            {
                StartMoment(momentIndex);
            }
        }

        int FirstOpenMoment()
        {
            for (int i = 0; i < mod.moments.Count; i++)
            {
                var rec = session.FindMoment(mod.moments[i].momentId);
                if (rec == null || string.IsNullOrEmpty(rec.chosenOptionId)) return i;
            }
            return mod.moments.Count;
        }

        void SetProgress(string text) => progressText.text = text;

        void StartMoment(int index)
        {
            momentIndex = index;
            var m = mod.moments[index];
            SetProgress($"Momento {index + 1} de {mod.moments.Count}");
            DataNeedsSessionStore.SetState(SessionState.MomentActive);
            DataNeedsSessionStore.Log("moment_started", "interaction", m.momentId);
            DataNeedsSessionStore.Save();
            PlayLines(m.contextLines, ShowOptions);
        }

        void ShowOptions()
        {
            StopVoice();
            var m = mod.moments[momentIndex];
            var rec = session.FindMoment(m.momentId);
            if (rec == null)
            {
                rec = new MomentRecord { momentId = m.momentId, dataNeed = m.dataNeed, position = momentIndex + 1 };
                session.moments.Add(rec);
            }

            // Ordem embaralhada e fixa para este momento (a mesma ao repetir o contexto ou retomar)
            if (rec.shownOrder.Count != m.options.Count)
            {
                var order = m.options.Select(o => o.optionId).ToList();
                if (cfg.randomizeMomentOptions)
                    QuizDraw.Shuffle(order, new System.Random(session.meetingSeed + momentIndex * 7919));
                rec.shownOrder = order;
                rec.optionsShownAt = DataNeedsSessionStore.Now();
                optionsShownTime = Time.realtimeSinceStartup;
                DataNeedsSessionStore.Log("options_shown", "interaction", m.momentId + ":" + string.Join(",", order));
                DataNeedsSessionStore.Save();
            }
            else if (optionsShownTime <= 0f)
            {
                optionsShownTime = Time.realtimeSinceStartup;
            }

            shownOptions = rec.shownOrder.Select(id => m.FindOption(id)).Where(o => o != null).ToList();
            chatCard.gameObject.SetActive(false);
            mascotSpeaking = false;
            StopTalking(null);
            optionsSheet.gameObject.SetActive(true);
            locked = false;
            selected = -1;
            for (int i = 0; i < optionButtons.Count; i++)
            {
                bool has = i < shownOptions.Count;
                optionButtons[i].gameObject.SetActive(has);
                if (has) optionButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = shownOptions[i].question;
            }
            RefreshOptionVisuals();
            LayoutRebuilder.ForceRebuildLayoutImmediate(optionsSheet);
        }

        void SelectOption(int i)
        {
            if (locked) return;
            selected = i;
            RefreshOptionVisuals();
        }

        void RefreshOptionVisuals()
        {
            for (int i = 0; i < optionButtons.Count; i++)
            {
                bool sel = i == selected;
                var img = optionButtons[i].GetComponent<Image>();
                img.color = sel ? DNUI.BlueLight : DNUI.Surface;
                DNUI.Ring(img, sel ? DNUI.Blue : DNUI.Transparent, 48, 6);
                var radio = optionButtons[i].transform.Find("Radio").GetComponent<Image>();
                radio.sprite = DNUI.IconSprite(sel ? "radio-on" : "radio-off");
                radio.color = sel ? DNUI.Blue : DNUI.TextMuted;
            }
            confirmQuestionButton.interactable = selected >= 0 && !locked;
        }

        void ReplayContext()
        {
            if (locked) return;
            DataNeedsSessionStore.Log("context_replayed", "interaction", mod.moments[momentIndex].momentId);
            PlayLines(mod.moments[momentIndex].contextLines, ShowOptions);
        }

        void AskConfirmQuestion()
        {
            if (selected < 0 || locked) return;
            var opt = shownOptions[selected];
            ShowPopup("Confirmar pergunta?",
                "Depois de confirmar, você não poderá trocar a pergunta neste momento.",
                "Sim, perguntar", ConfirmQuestion, "Escolher outra", null, opt.question);
        }

        void ConfirmQuestion()
        {
            if (locked || selected < 0) return;
            locked = true; // evita duplo envio
            confirmQuestionButton.interactable = false;
            var m = mod.moments[momentIndex];
            var opt = shownOptions[selected];
            var rec = session.FindMoment(m.momentId);
            rec.chosenOptionId = opt.optionId;
            rec.quality = opt.quality;
            rec.points = opt.points;
            rec.decisionSeconds = optionsShownTime > 0 ? Time.realtimeSinceStartup - optionsShownTime : 0f;
            rec.confirmedAt = DataNeedsSessionStore.Now();
            optionsShownTime = 0f;
            DataNeedsSessionStore.Log("question_confirmed", "interaction", m.momentId + ":" + opt.optionId);
            DataNeedsSessionStore.Save();

            var lines = new List<ScriptLine> { new ScriptLine { speaker = "participante", text = opt.question } };
            lines.AddRange(opt.responseLines);
            PlayLines(lines, () =>
            {
                if (momentIndex + 1 < mod.moments.Count) StartMoment(momentIndex + 1);
                else Closing();
            });
            // Não deixa voltar para antes da própria pergunta
            backButton.interactable = false;
        }

        void Closing()
        {
            SetProgress("Reunião concluída");
            DataNeedsSessionStore.SetState(SessionState.MeetingClosing);
            DataNeedsSessionStore.Save();
            PlayLines(mod.meetingClosing, () =>
            {
                SetProgress("Revisão das elicitações");
                navRow.gameObject.SetActive(false);
                reviewButton.gameObject.SetActive(true);
                StopVoice();
                StopTalking(null);
                StartCoroutine(HideStakeholders());
                LayoutRebuilder.ForceRebuildLayoutImmediate(chatCard);
            });
        }

        IEnumerator HideStakeholders()
        {
            var roots = characterRoots.Values.Where(t => t != null).ToList();
            var start = roots.Select(t => t.localScale).ToList();
            float t0 = 0f;
            while (t0 < 0.6f)
            {
                t0 += Time.deltaTime;
                float k = 1f - Mathf.SmoothStep(0f, 1f, t0 / 0.6f);
                for (int i = 0; i < roots.Count; i++) roots[i].localScale = start[i] * k;
                yield return null;
            }
            foreach (var r in roots) r.gameObject.SetActive(false);
        }

        void GoToReview()
        {
            DataNeedsSessionStore.SetState(SessionState.ReviewElicitations);
            DataNeedsSessionStore.Log("meeting_completed", "interaction", "");
            DataNeedsSessionStore.Save();
            SceneManager.LoadScene(DataNeedsQuizController.SceneName);
        }

        // ---------------------------------------------------------------- sair / popup

        void AskLeave()
        {
            ShowPopup("Sair da reunião?",
                "Seu progresso fica salvo. Você poderá retomar do momento em que parou.",
                "Sair", () =>
                {
                    DataNeedsSessionStore.Log("meeting_left", "interaction", "");
                    DataNeedsSessionStore.Save();
                    SceneManager.LoadScene("MissionScene");
                }, "Continuar na reunião", null);
        }

        void ShowPopup(string title, string body, string yes, Action onYes, string no, Action onNo, string quote = null)
        {
            if (popup != null) Destroy(popup.gameObject);
            var scrim = DNUI.Box(canvas, "Popup", DNUI.Scrim);
            popup = scrim.rectTransform;
            DNUI.Stretch(popup);
            DNPage.BuildPopupCard(popup, title, body, quote,
                yes, () => { ClosePopup(); onYes?.Invoke(); },
                no, () => { ClosePopup(); onNo?.Invoke(); });
        }

        void ClosePopup()
        {
            if (popup != null) Destroy(popup.gameObject);
            popup = null;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) { DataNeedsSessionStore.Log("app_paused", "technical", ""); DataNeedsSessionStore.Save(); }
            else DataNeedsSessionStore.Log("app_resumed", "technical", "");
        }
    }
}
