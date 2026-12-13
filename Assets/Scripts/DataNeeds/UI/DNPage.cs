using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Moldura das telas 2D do Data Needs, igual ao desenho aprovado:
    /// fundo azul (ou azul-claro com faixa azul em cima), cabeçalho branco sobre o azul
    /// ("← Voltar", "Introdução · 1 de 4" com barrinha de progresso, ou mascote com título)
    /// e um cartão branco com rolagem, com os botões DENTRO do cartão, embaixo.
    /// Medidas em unidades do canvas (1 px do desenho = 3).
    /// </summary>
    public class DNPage
    {
        public RectTransform Canvas { get; private set; }
        public RectTransform Root { get; private set; }
        public RectTransform Content { get; private set; }
        public RectTransform Footer { get; private set; }
        public ScrollRect ScrollRect { get; private set; }
        /// <summary>Texto da pílula à direita do cabeçalho de progresso (ex.: "Até 80 pontos").</summary>
        public TextMeshProUGUI HeaderPill { get; private set; }

        readonly Image background;
        readonly Image band;
        RectTransform popup;

        // posições (unidades do canvas, a partir do topo da área segura)
        const float HeaderTop = 60f;
        const float Side = 48f;

        public DNPage(string canvasName, int sortingOrder = 10)
        {
            Canvas = DNUI.MakeCanvas(canvasName, sortingOrder);
            background = DNUI.Box(Canvas, "Background", DNUI.Blue);
            DNUI.Stretch(background.rectTransform);
            band = DNUI.Box(Canvas, "Band", DNUI.Blue, 72);
            band.gameObject.SetActive(false);
            var safe = DNUI.SafeArea(Canvas);
            Root = DNUI.Node("Page", safe);
            DNUI.Stretch(Root);
        }

        // ------------------------------------------------------------------ tipos de tela

        /// <summary>Cabeçalho "← Voltar" (detalhes da missão, revisão do quiz, painel).</summary>
        public void NewBack(string backLabel, Action onBack, bool fitCard = false, float bandHeight = 0)
        {
            Begin(bandHeight);
            if (onBack != null) BackLink(backLabel ?? "Voltar", onBack);
            MakeCard(216, fitCard);
        }

        /// <summary>Cabeçalho com "Texto · i de n", barrinha de progresso, pílula opcional e X opcional.</summary>
        public void NewProgress(string label, int done, int total, Action onClose, string pill = null, float bandHeight = 0)
        {
            Begin(bandHeight);
            ProgressHeader(label, done, total, onClose, pill);
            MakeCard(pill != null ? 240 : 192, false);
        }

        /// <summary>Mascote grande à esquerda, sobre o azul, com etiqueta e título brancos ao lado.</summary>
        public void NewHero(string tag, string title, string progressLabel, int done, int total, Action onClose)
        {
            Begin(0);
            bool hasProgress = !string.IsNullOrEmpty(progressLabel);
            if (hasProgress) ProgressHeader(progressLabel, done, total, onClose, null);
            float top = hasProgress ? 174 : 84;

            var mascot = DNUI.Picture(Root, "HeroMascot", DataNeedsTheme.Get()?.mascot);
            var mrt = mascot.rectTransform;
            DNUI.Anchor(mrt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -top), new Vector2(410, 522));
            var shadow = mascot.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(14 / 255f, 51 / 255f, 99 / 255f, 0.30f);
            shadow.effectDistance = new Vector2(0, -16);

            var text = DNUI.Node("HeroText", Root);
            DNUI.TopStretch(text, top + 132, 300, 480, 54);
            DNUI.VLayout(text.gameObject, 24);
            if (!string.IsNullOrEmpty(tag)) DNUI.PillRow(text, tag, new Color(1, 1, 1, 0.22f), DNUI.White);
            var t = DNUI.Label(text, title, DNUI.FH1, DNUI.White, true);
            t.lineSpacing = -6;

            MakeCard(top + 522, false);
            mascot.transform.SetAsLastSibling(); // por cima do cartão, se encostar
        }

        /// <summary>Sem cabeçalho: só o cartão (resultado da conversa, resultado final).</summary>
        public void NewPlain(bool fitCard = true)
        {
            Begin(0);
            MakeCard(108, fitCard);
        }

        public void ScrollTop() => DNUI.ScrollToTop(ScrollRect);

        // ------------------------------------------------------------------ montagem

        void Begin(float bandHeight)
        {
            ClosePopup();
            DNUI.Clear(Root);
            HeaderPill = null;
            bool light = bandHeight > 0;
            background.color = light ? DNUI.BlueLight : DNUI.Blue;
            band.gameObject.SetActive(light);
            if (light)
            {
                var rt = band.rectTransform;
                rt.anchorMin = new Vector2(0, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(0.5f, 0);
                rt.offsetMin = new Vector2(0, -bandHeight);
                rt.offsetMax = new Vector2(0, 200); // passa do topo para esconder os cantos de cima
            }
        }

        void BackLink(string label, Action onBack)
        {
            var link = DNUI.Box(Root, "Back", new Color(1, 1, 1, 0.001f));
            DNUI.Anchor(link.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -HeaderTop + 24), new Vector2(560, 120));
            DNUI.HLayout(link.gameObject, 18, new RectOffset(30, 0, 0, 0), TextAnchor.MiddleLeft);
            DNUI.Icon(link.transform, "arrow-left", DNUI.White, 60);
            var t = DNUI.Label(link.transform, label, DNUI.FText, DNUI.White, true, TextAlignmentOptions.Left);
            t.enableWordWrapping = false;
            var b = link.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onBack());
        }

        void ProgressHeader(string label, int done, int total, Action onClose, string pill)
        {
            var head = DNUI.Node("Progress", Root);
            DNUI.TopStretch(head, HeaderTop, pill != null ? 120 : 84, 60, onClose != null ? 192 : 60);
            DNUI.VLayout(head.gameObject, pill != null ? 30 : 24);
            var row = DNUI.Row(head, 12);
            var t = DNUI.Label(row, label, pill != null ? DNUI.FText : DNUI.FCap, DNUI.White, true, TextAlignmentOptions.Left);
            t.enableWordWrapping = false;
            DNUI.Size(t, -1, -1, 1);
            if (pill != null)
            {
                var p = DNUI.Pill(row, pill, DNUI.YellowLight, DNUI.YellowText, DNUI.FCap, "HeaderPill");
                HeaderPill = p.GetComponentInChildren<TextMeshProUGUI>();
            }
            if (total > 0) DNUI.Segments(head, done, total, DNUI.White, new Color(1, 1, 1, 0.35f));

            if (onClose != null)
            {
                var close = DNUI.Box(Root, "Close", new Color(1, 1, 1, 0.001f));
                DNUI.Anchor(close.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -HeaderTop + 48), new Vector2(132, 132));
                var i = DNUI.Icon(close.transform, "close", DNUI.White, 72);
                DNUI.Center(i.rectTransform, 72);
                close.gameObject.AddComponent<Button>().onClick.AddListener(() => onClose());
            }
        }

        void MakeCard(float top, bool fit)
        {
            var card = DNUI.Box(Root, "Card", DNUI.White, 72);
            var crt = card.rectTransform;
            crt.anchorMin = new Vector2(0, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1);
            crt.anchoredPosition = new Vector2(0, -top);
            crt.sizeDelta = new Vector2(-Side * 2, 600);

            var scrollParent = DNUI.Node("ScrollParent", card.transform);
            DNUI.Stretch(scrollParent);
            Content = DNUI.Scroll(scrollParent, out var sr, 36, new RectOffset(48, 48, 48, 24));
            ScrollRect = sr;
            DNUI.Stretch((RectTransform)sr.transform);

            Footer = DNUI.Node("Footer", card.transform);
            Footer.anchorMin = new Vector2(0, 0);
            Footer.anchorMax = new Vector2(1, 0);
            Footer.pivot = new Vector2(0.5f, 0);
            Footer.anchoredPosition = Vector2.zero;
            DNUI.VLayout(Footer.gameObject, 30, new RectOffset(48, 48, 12, 48));

            var layout = card.gameObject.AddComponent<DNCardLayout>();
            layout.Init(crt, scrollParent, Footer, Content, top, Side, fit);
        }

        // ------------------------------------------------------------------ popup

        public void Popup(string title, string body, string yes, Action onYes, string no, Action onNo, string quote = null)
        {
            ClosePopup();
            var scrim = DNUI.Box(Canvas, "Popup", DNUI.Scrim);
            popup = scrim.rectTransform;
            DNUI.Stretch(popup);
            BuildPopupCard(popup, title, body, quote, yes, () => { ClosePopup(); onYes?.Invoke(); },
                no, () => { ClosePopup(); onNo?.Invoke(); });
        }

        public static RectTransform BuildPopupCard(RectTransform parent, string title, string body, string quote,
            string yes, Action onYes, string no, Action onNo)
        {
            var card = DNUI.Card(parent, DNUI.White, 72, 48, 42, "PopupCard");
            DNUI.Anchor(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(984, 0));
            DNUI.FitHeight(card.gameObject);
            DNUI.Label(card, title, DNUI.FH2, DNUI.Text, true);
            if (!string.IsNullOrEmpty(body)) DNUI.Label(card, body, DNUI.FText, DNUI.TextGray);
            if (!string.IsNullOrEmpty(quote))
            {
                var q = DNUI.Card(card, DNUI.BlueLight, 36, 36, 0, "Quote");
                DNUI.Label(q, "“" + quote + "”", DNUI.FText, DNUI.Text);
            }
            DNUI.Btn(card, yes, DNUI.ButtonStyle.Primary, onYes);
            if (!string.IsNullOrEmpty(no)) DNUI.Btn(card, no, DNUI.ButtonStyle.Neutral, onNo);
            return card;
        }

        public void ClosePopup()
        {
            if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
            popup = null;
        }

        // ------------------------------------------------------------------ blocos comuns

        /// <summary>Título do cartão (h2 do desenho).</summary>
        public static TextMeshProUGUI Title(Transform parent, string text, float size = DNUI.FH2)
            => DNUI.Label(parent, text, size, DNUI.Text, true, TextAlignmentOptions.TopLeft, "Title");

        public static void Row(Transform parent, Action<RectTransform> build, float spacing = 24)
        {
            var row = DNUI.Row(parent, spacing);
            build(row);
        }
    }

    /// <summary>
    /// Mantém o cartão da página do tamanho certo: vai até embaixo da tela (ou cresce só até
    /// o conteúdo, quando fit = true) e reserva o espaço dos botões fixos no rodapé do cartão.
    /// </summary>
    public class DNCardLayout : MonoBehaviour
    {
        RectTransform card, scroll, footer, content;
        float top, side;
        bool fit;

        public void Init(RectTransform card, RectTransform scroll, RectTransform footer, RectTransform content, float top, float side, bool fit)
        {
            this.card = card; this.scroll = scroll; this.footer = footer; this.content = content;
            this.top = top; this.side = side; this.fit = fit;
            Apply();
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            if (card == null) return;
            var parent = card.parent as RectTransform;
            if (parent == null) return;
            float avail = Mathf.Max(400f, parent.rect.height - top - side);
            bool hasFooter = false;
            foreach (Transform c in footer) if (c.gameObject.activeSelf) { hasFooter = true; break; }
            float footerH = hasFooter ? LayoutUtility.GetPreferredHeight(footer) : 0f;
            float h = avail;
            if (fit)
            {
                float want = LayoutUtility.GetPreferredHeight(content) + (hasFooter ? footerH : 24f);
                h = Mathf.Min(avail, Mathf.Max(want, 300f));
            }
            card.sizeDelta = new Vector2(card.sizeDelta.x, h);
            footer.sizeDelta = new Vector2(0, footerH);
            scroll.offsetMin = new Vector2(0, hasFooter ? footerH : 24f);
            scroll.offsetMax = Vector2.zero;
        }
    }
}
