using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public class RankingItemPrefabBuilder
{
    private static readonly Color White    = Color.white;
    private static readonly Color TextDark = new Color32(0x1A, 0x1A, 0x1A, 0xFF);

    private const string IconsPath = "Assets/UI/Icons/";
    private const string PrefabPath = "Assets/Resources/RankingItem.prefab";

    [MenuItem("Tools/Ranking Screen/Rebuild Item Prefab")]
    public static void Rebuild()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (prefabRoot == null)
        {
            Debug.LogError("Não encontrei o RankingItem.prefab em " + PrefabPath);
            return;
        }

        TMP_FontAsset instrumentSans = LoadInstrumentSansFont();
        Transform root = prefabRoot.transform;

        // As posições X abaixo usam AS MESMAS colunas do cabeçalho da tabela
        // (# 0-60 | Usuário 70-300 | Pontuação 380-500 | Combo 520-592)
        // pra ficar tudo alinhado certinho.

        // ---------- Badge de posição (círculo com o número, atrás do PosicaoText) ----------
        Transform posicaoT = root.Find("PosicaoText");
        if (posicaoT != null)
        {
            RectTransform posicaoRT = posicaoT.GetComponent<RectTransform>();
            posicaoRT.anchorMin = new Vector2(0f, 0.5f);
            posicaoRT.anchorMax = new Vector2(0f, 0.5f);
            posicaoRT.pivot = new Vector2(0.5f, 0.5f);
            posicaoRT.sizeDelta = new Vector2(56f, 56f);
            posicaoRT.anchoredPosition = new Vector2(30f, 0f); // centro da coluna "#" (0-60)

            TMP_Text posicaoTxt = posicaoT.GetComponent<TMP_Text>();
            posicaoTxt.color = White;
            posicaoTxt.fontStyle = FontStyles.Bold;
            posicaoTxt.fontSize = 28;
            posicaoTxt.alignment = TextAlignmentOptions.Center;
            posicaoTxt.raycastTarget = false;

            // O Fundo é IRMÃO do PosicaoText, não filho — um filho sempre desenha por
            // cima do gráfico do próprio pai (não importa a ordem de sibling dentro
            // dele), então como filho ele tapava o número sempre. Por isso agora ele
            // vive direto no root, com o MESMO rect do PosicaoText, e fica posicionado
            // logo antes dele na hierarquia pra desenhar atrás de verdade.
            Transform fundoAntigoT = posicaoT.Find("Fundo");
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

            badgeBg.transform.SetSiblingIndex(posicaoT.GetSiblingIndex()); // logo antes do texto
        }

        // ---------- Nome do jogador ----------
        Transform nomeT = root.Find("NomeText");
        if (nomeT != null)
        {
            RectTransform nomeRT = nomeT.GetComponent<RectTransform>();
            nomeRT.anchorMin = new Vector2(0f, 0.5f);
            nomeRT.anchorMax = new Vector2(0f, 0.5f);
            nomeRT.pivot = new Vector2(0f, 0.5f);
            nomeRT.sizeDelta = new Vector2(300f, 70f);
            nomeRT.anchoredPosition = new Vector2(70f, 0f); // começo da coluna "Usuário"

            TMP_Text nomeTxt = nomeT.GetComponent<TMP_Text>();
            nomeTxt.color = TextDark;
            nomeTxt.fontSize = 28;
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
            pontuacaoRT.sizeDelta = new Vector2(120f, 50f);
            pontuacaoRT.anchoredPosition = new Vector2(380f, 0f); // começo da coluna "Pontuação"

            TMP_Text pontuacaoTxt = pontuacaoT.GetComponent<TMP_Text>();
            pontuacaoTxt.color = TextDark;
            pontuacaoTxt.fontSize = 26;
            pontuacaoTxt.alignment = TextAlignmentOptions.MidlineLeft;
        }

        // ---------- Combo (fogo + número) ----------
        Transform comboT = root.Find("ComboText");
        if (comboT != null)
        {
            RectTransform comboRT = comboT.GetComponent<RectTransform>();
            comboRT.anchorMin = new Vector2(0f, 0.5f);
            comboRT.anchorMax = new Vector2(0f, 0.5f);
            comboRT.pivot = new Vector2(0f, 0.5f);
            comboRT.sizeDelta = new Vector2(90f, 50f);
            comboRT.anchoredPosition = new Vector2(520f, 0f); // começo da coluna "Combo"

            TMP_Text comboTxt = comboT.GetComponent<TMP_Text>();
            comboTxt.color = TextDark;
            comboTxt.fontSize = 26;
            comboTxt.alignment = TextAlignmentOptions.MidlineLeft;
        }

        // Aplica a fonte em tudo
        if (instrumentSans != null)
        {
            TMP_Text[] textos = prefabRoot.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in textos) t.font = instrumentSans;
        }

        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);
        Debug.Log("RankingItem.prefab reconstruído com sucesso!");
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