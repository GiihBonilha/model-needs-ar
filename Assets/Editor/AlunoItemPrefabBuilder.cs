using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class AlunoItemPrefabBuilder
{
    private static readonly Color White    = Color.white;
    private static readonly Color TextDark = new Color32(0x1A, 0x1A, 0x1A, 0xFF);
    private static readonly Color LabelGray = new Color32(0x6B, 0x72, 0x80, 0xFF);

    private const string IconsPath = "Assets/UI/Icons/";
    private const string PrefabPath = "Assets/Resources/AlunoItem.prefab";

    [MenuItem("Tools/Admin Screen/Rebuild Aluno Item Prefab")]
    public static void Rebuild()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (prefabRoot == null)
        {
            Debug.LogError("Não encontrei " + PrefabPath);
            return;
        }

        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();
        Transform root = prefabRoot.transform;

        LayoutElement rootLE = prefabRoot.GetComponent<LayoutElement>();
        if (rootLE == null) rootLE = prefabRoot.AddComponent<LayoutElement>();
        rootLE.preferredHeight = 96f;
        rootLE.minHeight = 96f;

        // ---------- Posição/medalha (mesmo esquema do RankingItem) ----------
        GameObject posicaoGO = GetOrCreate(root, "PosicaoText", typeof(TextMeshProUGUI));
        RectTransform posicaoRT = posicaoGO.GetComponent<RectTransform>();
        posicaoRT.anchorMin = new Vector2(0f, 0.5f);
        posicaoRT.anchorMax = new Vector2(0f, 0.5f);
        posicaoRT.pivot = new Vector2(0.5f, 0.5f);
        posicaoRT.sizeDelta = new Vector2(56f, 56f);
        posicaoRT.anchoredPosition = new Vector2(30f, 0f);
        TMP_Text posicaoTxt = posicaoGO.GetComponent<TMP_Text>();
        posicaoTxt.color = White;
        posicaoTxt.fontStyle = FontStyles.Bold;
        posicaoTxt.fontSize = 26;
        posicaoTxt.alignment = TextAlignmentOptions.Center;
        posicaoTxt.raycastTarget = false;

        // O Fundo é IRMÃO do PosicaoText, não filho — um filho sempre desenha por cima
        // do gráfico do próprio pai, então como filho ele tapava o número sempre.
        // Agora vive no root, com o MESMO rect do PosicaoText, posicionado logo antes
        // dele na hierarquia pra desenhar atrás de verdade.
        Transform fundoAntigoT = posicaoGO.transform.Find("Fundo");
        GameObject badgeBg = fundoAntigoT != null ? fundoAntigoT.gameObject : GetOrCreate(root, "Fundo", typeof(Image));
        badgeBg.transform.SetParent(root, false);

        RectTransform badgeBgRT = badgeBg.GetComponent<RectTransform>();
        badgeBgRT.anchorMin = posicaoRT.anchorMin;
        badgeBgRT.anchorMax = posicaoRT.anchorMax;
        badgeBgRT.pivot = posicaoRT.pivot;
        badgeBgRT.sizeDelta = posicaoRT.sizeDelta;
        badgeBgRT.anchoredPosition = posicaoRT.anchoredPosition;

        Image badgeBgImg = badgeBg.GetComponent<Image>();
        badgeBgImg.preserveAspect = true;
        badgeBgImg.raycastTarget = false;
        ApplySprite(badgeBgImg, "rank-badge-default");

        badgeBg.transform.SetSiblingIndex(posicaoGO.transform.GetSiblingIndex());

        // ---------- Nome ----------
        Transform nomeT = root.Find("NomeText");
        if (nomeT != null)
        {
            RectTransform nomeRT = nomeT.GetComponent<RectTransform>();
            nomeRT.anchorMin = new Vector2(0f, 0.5f);
            nomeRT.anchorMax = new Vector2(0f, 0.5f);
            nomeRT.pivot = new Vector2(0f, 0.5f);
            nomeRT.sizeDelta = new Vector2(300f, 70f);
            nomeRT.anchoredPosition = new Vector2(171f, 0f);
            TMP_Text nomeTxt = nomeT.GetComponent<TMP_Text>();
            nomeTxt.color = TextDark;
            nomeTxt.fontSize = 24;
            nomeTxt.alignment = TextAlignmentOptions.MidlineLeft;
            nomeTxt.enableWordWrapping = true;
        }

        // ---------- Pontuação ----------
        Transform pontuacaoT = root.Find("PontuacaoText");
        if (pontuacaoT != null)
        {
            RectTransform pontuacaoRT = pontuacaoT.GetComponent<RectTransform>();
            pontuacaoRT.anchorMin = new Vector2(0f, 0.5f);
            pontuacaoRT.anchorMax = new Vector2(0f, 0.5f);
            pontuacaoRT.pivot = new Vector2(0f, 0.5f);
            pontuacaoRT.sizeDelta = new Vector2(120f, 100f);
            pontuacaoRT.anchoredPosition = new Vector2(630f, 0f);
            TMP_Text pontuacaoTxt = pontuacaoT.GetComponent<TMP_Text>();
            pontuacaoTxt.color = TextDark;
            pontuacaoTxt.fontSize = 22;
            pontuacaoTxt.alignment = TextAlignmentOptions.MidlineLeft;
        }

        // ---------- Combo ----------
        Transform comboT = root.Find("ComboText");
        if (comboT != null)
        {
            RectTransform comboRT = comboT.GetComponent<RectTransform>();
            comboRT.anchorMin = new Vector2(0f, 0.5f);
            comboRT.anchorMax = new Vector2(0f, 0.5f);
            comboRT.pivot = new Vector2(0f, 0.5f);
            comboRT.sizeDelta = new Vector2(90f, 50f);
            comboRT.anchoredPosition = new Vector2(793f, 0f);
            TMP_Text comboTxt = comboT.GetComponent<TMP_Text>();
            comboTxt.color = TextDark;
            comboTxt.fontSize = 22;
            comboTxt.alignment = TextAlignmentOptions.MidlineLeft;
        }

        // ---------- Botão de resetar (ícone, sem texto) ----------
        Transform resetT = root.Find("BotaoReset");
        if (resetT != null)
        {
            RectTransform resetRT = resetT.GetComponent<RectTransform>();
            resetRT.anchorMin = new Vector2(0f, 0.5f);
            resetRT.anchorMax = new Vector2(0f, 0.5f);
            resetRT.pivot = new Vector2(0.5f, 0.5f);
            resetRT.sizeDelta = new Vector2(44f, 44f);
            resetRT.anchoredPosition = new Vector2(920f, 0f);

            Image resetImg = resetT.GetComponent<Image>();
            if (resetImg == null) resetImg = resetT.gameObject.AddComponent<Image>();
            resetImg.color = new Color(0, 0, 0, 0); // fundo invisível — só o ícone aparece

            GameObject resetIcone = GetOrCreate(resetT, "Icone", typeof(Image));
            Stretch(resetIcone.GetComponent<RectTransform>());
            Image resetIconeImg = resetIcone.GetComponent<Image>();
            ApplySprite(resetIconeImg, "icon-reset");
            resetIconeImg.color = LabelGray;
            resetIconeImg.type = Image.Type.Simple;
        }

        if (instrumentSans != null)
        {
            foreach (TMP_Text t in prefabRoot.GetComponentsInChildren<TMP_Text>(true)) t.font = instrumentSans;
        }

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);
        Debug.Log("AlunoItem.prefab reconstruído com sucesso!");
    }

    private static GameObject GetOrCreate(Transform parent, string name, params System.Type[] components)
    {
        Transform existing = parent.Find(name);
        if (existing != null) return existing.gameObject;

        System.Type[] all = new System.Type[components.Length + 1];
        all[0] = typeof(RectTransform);
        components.CopyTo(all, 1);

        GameObject go = new GameObject(name, all);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static bool ApplySprite(Image img, string fileName)
    {
        string path = IconsPath + fileName + ".png";
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) return false;

        img.sprite = sprite;
        img.type = Image.Type.Simple;
        return true;
    }

    private static TMP_FontAsset LoadInstrumentSansFont()
    {
        string[] guidsRegular = AssetDatabase.FindAssets("Instrument Regular t:TMP_FontAsset");
        if (guidsRegular.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guidsRegular[0]));

        string[] guids = AssetDatabase.FindAssets("Instrument t:TMP_FontAsset");
        if (guids.Length == 0) return null;

        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }
}