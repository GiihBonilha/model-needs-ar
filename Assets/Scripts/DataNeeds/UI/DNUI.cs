using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Pequeno kit para montar as telas do Data Needs por código (uGUI + TextMeshPro),
    /// no padrão das telas aprovadas: fundo azul, cartões brancos arredondados, botões em pílula.
    /// Medidas: o canvas tem 1080 de largura e o desenho aprovado tem 360 px, então 1 px do desenho = 3 unidades.
    /// Ícones: imagens brancas em Resources/DataNeeds/Icons (a fonte do app não tem símbolos como ✓ ou ✕).
    /// </summary>
    public static class DNUI
    {
        // Paleta das telas aprovadas
        public static readonly Color Blue = Hex("388AF8");
        public static readonly Color BlueDark = Hex("1F5BAB");
        public static readonly Color BlueMid = Hex("7AB4F8");
        public static readonly Color BlueLight = Hex("E8F2FF");
        public static readonly Color BlueBorder = Hex("C4DDFF");
        public static readonly Color Line = Hex("E3EAF5");
        public static readonly Color Text = Hex("474747");
        public static readonly Color TextGray = Hex("6B7280");
        public static readonly Color TextMuted = Hex("9CA3AF");
        public static readonly Color Surface = Hex("F3F5F7");
        public static readonly Color White = Color.white;
        public static readonly Color Yellow = Hex("FECE30");
        public static readonly Color YellowLight = Hex("FFF6D8");
        public static readonly Color YellowText = Hex("7A5A00");
        public static readonly Color Green = Hex("34C759");
        public static readonly Color GreenLight = Hex("D6F4DE");
        public static readonly Color GreenText = Hex("1E7A3A");
        public static readonly Color Red = Hex("EF4444");
        public static readonly Color RedLight = Hex("FCDDDD");
        public static readonly Color RedText = Hex("B42318");
        public static readonly Color RedDark = Hex("7F1D1D");
        public static readonly Color Scrim = new Color(10 / 255f, 20 / 255f, 40 / 255f, 0.55f);
        public static readonly Color Transparent = new Color(1, 1, 1, 0);

        // Tamanhos de texto (px do desenho × 3)
        public const float FH1 = 66, FH2 = 60, FBody = 45, FText = 42, FSmall = 39, FCap = 36, FTiny = 33, FBtn = 45;
        public const float BtnH = 144;

        public const float RefWidth = 1080f;
        public const float RefHeight = 2340f;

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public static Color Alpha(Color c, float a) { c.a = a; return c; }

        // ---------- fontes ----------
        static TMP_FontAsset Regular => DataNeedsTheme.Get()?.regularFont ?? TMP_Settings.defaultFontAsset;
        static TMP_FontAsset Bold => DataNeedsTheme.Get()?.boldFont ?? Regular;

        // ---------- sprites arredondados gerados por código (9-slice) ----------
        static readonly Dictionary<int, Sprite> roundCache = new Dictionary<int, Sprite>();

        public static Sprite Rounded(int radius) => RoundedSprite(radius, 0);

        /// <summary>Contorno arredondado (só a borda), para cartões e botões com borda.</summary>
        public static Sprite RoundedRing(int radius, int thickness) => RoundedSprite(radius, Mathf.Max(1, thickness));

        static Sprite RoundedSprite(int radius, int ring)
        {
            radius = Mathf.Clamp(radius, 2, 80);
            int key = radius * 1000 + ring;
            if (roundCache.TryGetValue(key, out var s) && s != null) return s;
            int size = radius * 2 + 4;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float r = radius;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, size - r);
                    float cy = Mathf.Clamp(y + 0.5f, r, size - r);
                    // distância até a borda externa (forma arredondada)
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float edge = Mathf.Min(x + 0.5f, y + 0.5f, size - x - 0.5f, size - y - 0.5f);
                    float inside = (d > 0f) ? r - d : edge;           // > 0 = dentro
                    if (d <= 0f) inside = Mathf.Min(edge, r);
                    float a = Mathf.Clamp01(inside + 0.5f);
                    if (ring > 0) a *= Mathf.Clamp01(ring - inside + 0.5f); // só a faixa da borda
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            float b = radius + 1;
            s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            roundCache[key] = s;
            return s;
        }

        // ---------- ícones ----------
        static readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();

        public static Sprite IconSprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (iconCache.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("DataNeeds/Icons/" + name);
            if (s == null)
            {
                var tex = Resources.Load<Texture2D>("DataNeeds/Icons/" + name);
                if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (s == null) Debug.LogWarning("[DataNeeds] Ícone não encontrado: " + name);
            iconCache[name] = s;
            return s;
        }

        /// <summary>Ícone branco tingido com a cor pedida (tamanho fixo no layout).</summary>
        public static Image Icon(Transform parent, string name, Color color, float size, string objName = null)
        {
            var img = Picture(parent, objName ?? ("Icon_" + name), IconSprite(name));
            if (img.sprite != null) img.color = color;
            Size(img, size, size, 0, size);
            img.GetComponent<LayoutElement>().minWidth = size;
            return img;
        }

        /// <summary>Quadradinho azul-claro com ícone azul (listas das regras e do quiz).</summary>
        public static Image IconTile(Transform parent, string icon, float size = 108)
        {
            var box = Box(parent, "IconTile", BlueLight, Mathf.RoundToInt(size * 0.28f));
            Size(box, size, size, 0, size);
            box.GetComponent<LayoutElement>().minWidth = size;
            var i = Icon(box.transform, icon, Blue, size * 0.56f);
            Center(i.rectTransform, size * 0.56f);
            return box;
        }

        /// <summary>Botão redondo azul-claro com ícone (ex.: repetir contexto).</summary>
        public static Button IconButton(Transform parent, string icon, Action onClick, float size = 120, string name = "IconButton")
        {
            var box = Box(parent, name, BlueLight, Mathf.RoundToInt(size / 2));
            Size(box, size, size, 0, size);
            box.GetComponent<LayoutElement>().minWidth = size;
            var i = Icon(box.transform, icon, Blue, size * 0.55f);
            Center(i.rectTransform, size * 0.55f);
            var b = box.gameObject.AddComponent<Button>();
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        public static void Center(RectTransform rt, float size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(size, size);
        }

        // ---------- base ----------
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || UnityEngine.Object.FindObjectOfType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            UnityEngine.Object.DontDestroyOnLoad(es); // evita sumir se a cena não tiver um
        }

        public static RectTransform MakeCanvas(string name, int sortingOrder)
        {
            EnsureEventSystem();
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<UnityEngine.Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.matchWidthOrHeight = 0f; // casa pela largura (celular em pé)
            return go.GetComponent<RectTransform>();
        }

        /// <summary>Área segura (notch/barra de navegação) dentro do canvas.</summary>
        public static RectTransform SafeArea(RectTransform canvas)
        {
            var rt = Node("SafeArea", canvas);
            Stretch(rt);
            rt.gameObject.AddComponent<DNSafeArea>();
            return rt;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Preso ao topo, de lado a lado (left/right = margens), com altura fixa.</summary>
        public static void TopStretch(RectTransform rt, float top, float height, float left = 0, float right = 0)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(left, -top - height);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static void IgnoreLayout(Component c)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
        }

        public static Image Box(Transform parent, string name, Color color, int radius = 0)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (radius > 0)
            {
                img.sprite = Rounded(radius);
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
            }
            return img;
        }

        /// <summary>Adiciona (ou atualiza) a borda arredondada de uma caixa. Fica por cima, fora do layout.</summary>
        public static Image Ring(Image host, Color color, int radius, int thickness)
        {
            var t = host.transform.Find("Ring");
            Image ring;
            if (t == null)
            {
                var rt = Node("Ring", host.transform);
                Stretch(rt);
                ring = rt.gameObject.AddComponent<Image>();
                ring.raycastTarget = false;
                ring.type = Image.Type.Sliced;
                IgnoreLayout(ring);
            }
            else ring = t.GetComponent<Image>();
            ring.sprite = RoundedRing(radius, thickness);
            ring.pixelsPerUnitMultiplier = 1f;
            ring.color = color;
            ring.enabled = color.a > 0.001f;
            return ring;
        }

        public static Image Picture(Transform parent, string name, Sprite sprite, bool preserveAspect = true)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = preserveAspect;
            img.raycastTarget = false;
            if (sprite == null) img.color = Transparent;
            return img;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float size, Color color,
            bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, string name = "Text")
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = bold ? Bold : Regular;
            t.text = text ?? "";
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.enableWordWrapping = true;
            t.richText = true;
            t.raycastTarget = false;
            t.lineSpacing = 4f;
            if (bold) t.fontStyle = FontStyles.Bold;
            return t;
        }

        public static VerticalLayoutGroup VLayout(GameObject go, float spacing, RectOffset padding = null,
            TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = go.GetComponent<VerticalLayoutGroup>() ?? go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding ?? new RectOffset(0, 0, 0, 0);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HLayout(GameObject go, float spacing, RectOffset padding = null,
            TextAnchor align = TextAnchor.MiddleLeft, bool expandWidth = false)
        {
            var h = go.GetComponent<HorizontalLayoutGroup>() ?? go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = padding ?? new RectOffset(0, 0, 0, 0);
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = expandWidth;
            h.childForceExpandHeight = false;
            return h;
        }

        public static LayoutElement Size(Component c, float prefW = -1, float prefH = -1, float flexW = -1, float minH = -1)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = prefW;
            le.preferredHeight = prefH;
            le.flexibleWidth = flexW;
            if (minH >= 0) le.minHeight = minH;
            return le;
        }

        public static void FitHeight(GameObject go)
        {
            var f = go.GetComponent<ContentSizeFitter>() ?? go.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        }

        /// <summary>Cartão com fundo arredondado e layout vertical.</summary>
        public static RectTransform Card(Transform parent, Color color, int radius = 36, int pad = 36, float spacing = 24, string name = "Card")
        {
            var img = Box(parent, name, color, radius);
            VLayout(img.gameObject, spacing, new RectOffset(pad, pad, pad, pad));
            return img.rectTransform;
        }

        /// <summary>Cartão branco com borda colorida (ex.: "Sua escolha" com borda amarela).</summary>
        public static RectTransform BorderCard(Transform parent, Color border, Color fill, int radius = 48, int pad = 36, float spacing = 24, string name = "Card")
        {
            var img = Box(parent, name, fill, radius);
            VLayout(img.gameObject, spacing, new RectOffset(pad, pad, pad, pad));
            Ring(img, border, radius, 6);
            return img.rectTransform;
        }

        /// <summary>Linha horizontal; build monta os filhos.</summary>
        public static RectTransform Row(Transform parent, float spacing, TextAnchor align = TextAnchor.MiddleLeft, string name = "Row")
        {
            var row = Node(name, parent);
            HLayout(row.gameObject, spacing, null, align);
            return row;
        }

        public static RectTransform Column(Transform parent, float spacing, float flexW = 1, string name = "Col")
        {
            var col = Node(name, parent);
            VLayout(col.gameObject, spacing);
            if (flexW >= 0) Size(col, -1, -1, flexW);
            return col;
        }

        /// <summary>Espaço flexível dentro de uma linha (empurra o resto para a direita).</summary>
        public static void Spacer(Transform row)
        {
            var s = Node("Spacer", row);
            Size(s, 0, 0, 1);
        }

        public enum ButtonStyle { Primary, Secondary, Yellow, Ghost, Danger, Neutral }

        public static Button Btn(Transform parent, string label, ButtonStyle style, Action onClick, float height = BtnH,
            string name = "Button", string trailingIcon = null)
        {
            Color bg, fg, border = Transparent;
            switch (style)
            {
                case ButtonStyle.Secondary: bg = White; fg = Blue; border = BlueMid; break;
                case ButtonStyle.Neutral: bg = White; fg = Text; border = Line; break;
                case ButtonStyle.Yellow: bg = Yellow; fg = Text; break;
                case ButtonStyle.Ghost: bg = Transparent; fg = Blue; break;
                case ButtonStyle.Danger: bg = Red; fg = White; break;
                default: bg = Blue; fg = White; break;
            }
            int radius = Mathf.RoundToInt(Mathf.Min(height / 2f, 72f));
            var img = Box(parent, name, bg, radius);
            if (style == ButtonStyle.Ghost) img.color = new Color(1, 1, 1, 0.001f); // continua recebendo clique
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.disabledColor = new Color(1, 1, 1, 0.5f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            if (border.a > 0) Ring(img, border, radius, 5);

            var inner = Node("Inner", img.transform);
            Stretch(inner, 36, 36, 0, 0);
            HLayout(inner.gameObject, 18, null, TextAnchor.MiddleCenter);
            var t = Label(inner, label, height < 120 ? FSmall : FBtn, fg, true, TextAlignmentOptions.Center, "Label");
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Ellipsis;
            if (!string.IsNullOrEmpty(trailingIcon)) Icon(inner, trailingIcon, fg, 54);
            Size(img, -1, height, -1, height);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        /// <summary>Botão pequeno só com ícone (setas do chat).</summary>
        public static Button ArrowBtn(Transform parent, string icon, bool filled, Action onClick, string name)
        {
            var img = Box(parent, name, filled ? Blue : White, 60);
            if (!filled) Ring(img, BlueMid, 60, 5);
            Size(img, 168, 120, 0, 120);
            img.GetComponent<LayoutElement>().minWidth = 168;
            var i = Icon(img.transform, icon, filled ? White : Blue, 66);
            Center(i.rectTransform, 66);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.disabledColor = new Color(1, 1, 1, 0.4f);
            b.colors = colors;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        public static void SetLabel(Button b, string text)
        {
            var t = b.GetComponentInChildren<TextMeshProUGUI>(true);
            if (t != null) t.text = text;
        }

        /// <summary>Chip/pílula de texto (ex.: "Completa · 50 pontos"), com ícone opcional à esquerda.</summary>
        public static Image Pill(Transform parent, string text, Color bg, Color fg, float fontSize = FCap, string name = "Pill", string icon = null)
        {
            var img = Box(parent, name, bg, 48);
            HLayout(img.gameObject, 12, new RectOffset(30, 30, 12, 12), TextAnchor.MiddleCenter);
            var fit = img.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            if (!string.IsNullOrEmpty(icon)) Icon(img.transform, icon, fg, fontSize);
            var t = Label(img.transform, text, fontSize, fg, true, TextAlignmentOptions.Center, "PillText");
            t.enableWordWrapping = false;
            return img;
        }

        /// <summary>Pílula dentro de uma linha (para não esticar na largura do pai).</summary>
        public static Image PillRow(Transform parent, string text, Color bg, Color fg, float fontSize = FCap, string icon = null)
        {
            var row = Row(parent, 0, TextAnchor.MiddleLeft, "PillRow");
            return Pill(row, text, bg, fg, fontSize, "Pill", icon);
        }

        /// <summary>Segmentos de progresso (Introdução 1 de 4, Revisão 1 de 7...).</summary>
        public static RectTransform Segments(Transform parent, int done, int total, Color on, Color off, float height = 12)
        {
            var row = Node("Segments", parent);
            HLayout(row.gameObject, 12, null, TextAnchor.MiddleLeft, true);
            Size(row, -1, height, -1, height);
            for (int i = 0; i < total; i++)
            {
                var s = Box(row, "Seg" + i, i < done ? on : off, Mathf.RoundToInt(height / 2));
                Size(s, -1, height, 1, height);
            }
            return row;
        }

        /// <summary>Barra de progresso simples.</summary>
        public static Image Bar(Transform parent, float pct, Color fill, Color track, float height = 30)
        {
            var bg = Box(parent, "Bar", track, Mathf.RoundToInt(height / 2));
            Size(bg, -1, height, -1, height);
            var f = Box(bg.transform, "Fill", fill, Mathf.RoundToInt(height / 2));
            var rt = f.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(pct), 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            f.gameObject.SetActive(pct > 0.001f);
            return bg;
        }

        /// <summary>Linha divisória fina.</summary>
        public static Image Divider(Transform parent, Color? color = null)
        {
            var line = Box(parent, "Line", color ?? Line);
            Size(line, -1, 3, -1, 3);
            return line;
        }

        /// <summary>Mascote pequeno (caixa de apoio, feedback).</summary>
        public static Image MascotSmall(Transform parent, float height = 120)
        {
            var pic = Picture(parent, "Mascot", DataNeedsTheme.Get()?.mascot);
            Size(pic, height * 0.8f, height, 0, height);
            pic.GetComponent<LayoutElement>().minWidth = height * 0.8f;
            return pic;
        }

        /// <summary>Caixa com mascote pequeno à esquerda, título em negrito e texto (apoio/feedback/nota).</summary>
        public static RectTransform MascotNote(Transform parent, Color bg, string title, string body,
            out TextMeshProUGUI titleText, out TextMeshProUGUI bodyText, string name = "MascotNote")
        {
            var box = Box(parent, name, bg, 42);
            HLayout(box.gameObject, 30, new RectOffset(36, 36, 36, 36), TextAnchor.UpperLeft);
            MascotSmall(box.transform, 114);
            var col = Column(box.transform, 12);
            titleText = Label(col, title ?? "", FSmall, Text, true, TextAlignmentOptions.TopLeft, "Title");
            titleText.gameObject.SetActive(!string.IsNullOrEmpty(title));
            bodyText = Label(col, body ?? "", FSmall, Text, false, TextAlignmentOptions.TopLeft, "Body");
            return box.rectTransform;
        }

        /// <summary>Rótulo pequeno cinza seguido de texto (ex.: "Descrição do cenário").</summary>
        public static TextMeshProUGUI Field(Transform parent, string label, string text, float size = FText, float gap = 6)
        {
            var wrap = Column(parent, gap, -1, "Field");
            Label(wrap, label, FCap, TextGray, false, TextAlignmentOptions.TopLeft, "FieldLabel");
            return Label(wrap, text, size, Text, false, TextAlignmentOptions.TopLeft, "FieldText");
        }

        /// <summary>Área com rolagem; devolve o "content" (layout vertical que cresce com os filhos).</summary>
        public static RectTransform Scroll(Transform parent, out ScrollRect scrollRect, float spacing = 36, RectOffset padding = null)
        {
            var root = Node("Scroll", parent);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = Transparent;
            scrollRect = root.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 40f;

            var viewport = Node("Viewport", root);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vimg = viewport.gameObject.AddComponent<Image>();
            vimg.color = Transparent;

            var content = Node("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            VLayout(content.gameObject, spacing, padding ?? new RectOffset(48, 48, 48, 24));
            FitHeight(content.gameObject);

            scrollRect.viewport = viewport;
            scrollRect.content = content;
            return content;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var go = t.GetChild(i).gameObject;
                go.SetActive(false); // some já neste frame (o Destroy só vale no fim do frame)
                UnityEngine.Object.Destroy(go);
            }
        }

        public static void ScrollToTop(ScrollRect sr)
        {
            if (sr == null) return;
            UnityEngine.Canvas.ForceUpdateCanvases();
            sr.verticalNormalizedPosition = 1f;
        }

        public static string Pts(int v) => v == 1 ? "1 ponto" : v + " pontos";

        /// <summary>Cores do selo de qualidade (cor + texto, nunca só cor).</summary>
        public static void QualityColors(string quality, out Color bg, out Color fg)
        {
            switch (quality)
            {
                case "complete": bg = GreenLight; fg = GreenText; break;
                case "partial": bg = YellowLight; fg = YellowText; break;
                default: bg = RedLight; fg = RedText; break;
            }
        }

        /// <summary>Ícone do selo de qualidade (só a completa tem ícone, como no desenho).</summary>
        public static string QualityIcon(string quality) => quality == "complete" ? "check" : null;

        /// <summary>Rótulo curto usado nos selos ("Parcial" em vez de "Parcialmente completa").</summary>
        public static string QualityShort(string quality)
        {
            switch (quality)
            {
                case "complete": return "Completa";
                case "partial": return "Parcial";
                default: return "Fraca";
            }
        }
    }

    /// <summary>Ajusta o RectTransform à Screen.safeArea (notch, barras do Android).</summary>
    public class DNSafeArea : MonoBehaviour
    {
        Rect last;
        RectTransform rt;

        void Awake() { rt = GetComponent<RectTransform>(); Apply(); }
        void Update() { if (Screen.safeArea != last) Apply(); }

        void Apply()
        {
            last = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Vector2 min = last.position, max = last.position + last.size;
            min.x /= Screen.width; min.y /= Screen.height;
            max.x /= Screen.width; max.y /= Screen.height;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
