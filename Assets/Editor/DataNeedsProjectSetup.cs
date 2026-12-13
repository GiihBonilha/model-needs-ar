using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace RE4AI.DataNeeds.EditorTools
{
    /// <summary>
    /// Menu RE4AI > Data Needs > Configurar cenas do Data Needs.
    /// - Importa o mascote como Sprite e cria o tema (fontes e imagens) em Resources/DataNeeds.
    /// - Cria as cenas 2D DataNeedsIntroScene e DataNeedsQuizScene (só câmera, EventSystem e controlador).
    /// - Coloca essas cenas e a ARScene_DataNeeds no Build Settings.
    /// - Roda um autoteste da pontuação e do sorteio do quiz.
    /// Não mexe na ARScene_DataNeeds: o controlador da reunião entra por código (DataNeedsBootstrap).
    /// </summary>
    public static class DataNeedsProjectSetup
    {
        const string Tag = "[DataNeedsSetup]";
        const string ScenesDir = "Assets/Scenes";
        const string MascotPath = "Assets/UI/DataNeeds/mascote-corpo.png";
        const string ThemePath = "Assets/Resources/DataNeeds/DataNeedsTheme.asset";

        [MenuItem("RE4AI/Data Needs/Configurar cenas do Data Needs")]
        public static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var active = SceneManager.GetActiveScene().path;
            bool ok = Setup();
            if (!string.IsNullOrEmpty(active)) EditorSceneManager.OpenScene(active);
            EditorUtility.DisplayDialog("Data Needs",
                ok ? "Cenas, tema e Build Settings configurados. O autoteste passou (detalhes no Console)."
                   : "Configurado, mas o autoteste encontrou problemas. Veja o Console.", "Ok");
        }

        [MenuItem("RE4AI/Data Needs/Rodar autoteste (pontuação e sorteio)")]
        public static void RunSelfTestMenu() => SelfTest();

        /// <summary>Para o build.ps1 -Mode setup.</summary>
        public static void RunBatch()
        {
            int code = 0;
            try { code = Setup() ? 0 : 4; }
            catch (Exception e) { Debug.LogError($"{Tag} FAILED: {e}"); code = 5; }
            Debug.Log($"{Tag} {(code == 0 ? "SETUP_OK" : "SETUP_FAILED")}");
            EditorApplication.Exit(code);
        }

        static bool Setup()
        {
            ImportMascot();
            ImportIcons();
            CreateTheme();
            var intro = CreateScene(DataNeedsIntroController.SceneName, typeof(DataNeedsIntroController));
            var quiz = CreateScene(DataNeedsQuizController.SceneName, typeof(DataNeedsQuizController));
            AddToBuildSettings(intro, quiz, $"{ScenesDir}/{DataNeedsMeetingController.SceneName}.unity");
            AssetDatabase.SaveAssets();
            return SelfTest();
        }

        static void ImportMascot()
        {
            AssetDatabase.ImportAsset(MascotPath, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(MascotPath) as TextureImporter;
            if (imp == null) { Debug.LogWarning($"{Tag} Mascote não encontrado em {MascotPath}"); return; }
            if (imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled || !imp.alphaIsTransparency)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
        }

        /// <summary>Ícones brancos do Data Needs (Resources/DataNeeds/Icons) como Sprite, sem compressão.</summary>
        static void ImportIcons()
        {
            const string dir = "Assets/Resources/DataNeeds/Icons";
            AssetDatabase.ImportAsset(dir, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(p) is TextureImporter imp)) continue;
                if (imp.textureType == TextureImporterType.Sprite && !imp.mipmapEnabled
                    && imp.textureCompression == TextureImporterCompression.Uncompressed) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }

        static Sprite LoadSprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) s = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (s == null) Debug.LogWarning($"{Tag} Sprite não encontrado: {path}");
            return s;
        }

        static void CreateTheme()
        {
            var theme = AssetDatabase.LoadAssetAtPath<DataNeedsTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<DataNeedsTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            // Só preenche o que está vazio, para não desfazer trocas feitas no Inspector
            if (theme.regularFont == null)
                theme.regularFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/InstrumentSans/InstrumentSans-Regular SDF.asset");
            if (theme.boldFont == null)
                theme.boldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/InstrumentSans/InstrumentSans-Bold SDF.asset");
            if (theme.mascot == null) theme.mascot = LoadSprite(MascotPath);
            // Cliente usa o modelo antigo do Gerente; Marina usa o modelo antigo do Cliente
            if (theme.avatarCliente == null) theme.avatarCliente = LoadSprite("Assets/UI/Icons/avatar-gerente.png");
            if (theme.avatarMarina == null) theme.avatarMarina = LoadSprite("Assets/UI/Icons/avatar-cliente.png");
            if (theme.logo == null) theme.logo = LoadSprite("Assets/UI/Icons/logo.png");
            if (theme.missionImage == null) theme.missionImage = LoadSprite("Assets/UI/Icons/mission-icon-2.png");
            if (theme.trophy == null) theme.trophy = LoadSprite("Assets/UI/Icons/trophy-icon.png");
            EditorUtility.SetDirty(theme);
            Debug.Log($"{Tag} Tema em {ThemePath}");
        }

        static string CreateScene(string name, Type controller)
        {
            string path = $"{ScenesDir}/{name}.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x38, 0x8A, 0xF8, 0xFF);
            cam.orthographic = true;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            new GameObject(controller.Name, controller);

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"{Tag} Cena criada: {path}");
            return path;
        }

        static void AddToBuildSettings(params string[] paths)
        {
            var list = EditorBuildSettings.scenes.ToList();
            foreach (var p in paths)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(p) == null) { Debug.LogWarning($"{Tag} Cena não existe: {p}"); continue; }
                var existing = list.FindIndex(s => s.path == p);
                if (existing >= 0) list[existing].enabled = true;
                else list.Add(new EditorBuildSettingsScene(p, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log($"{Tag} Build Settings: " + string.Join(", ", list.Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path))));
        }

        // ------------------------------------------------------------------ autoteste

        static bool SelfTest()
        {
            var fails = new List<string>();
            void Check(bool cond, string what) { if (!cond) fails.Add(what); }
            bool Near(double a, double b) => Math.Abs(a - b) < 0.01;

            DataNeedsContentLoader.Reload();
            var cfg = DataNeedsContentLoader.Config;
            var mod = DataNeedsContentLoader.Module;
            var bank = DataNeedsContentLoader.Bank;
            Check(cfg != null && mod != null && bank != null, "conteúdo carregado");
            if (fails.Count > 0) return Report(fails);

            var errors = DataNeedsContentLoader.Validate(cfg, mod, bank);
            foreach (var e in errors) fails.Add("validação: " + e);

            // Conversa: 7 momentos, 50/30/10 => min 70, max 350
            Check(DataNeedsScoring.ConversationRawMax(mod) == 350, "conversa máx 350");
            Check(DataNeedsScoring.ConversationRawMin(mod) == 70, "conversa mín 70");
            Check(Near(DataNeedsScoring.Conversation(350, mod, cfg), 400), "350 -> 400");
            Check(Near(DataNeedsScoring.Conversation(70, mod, cfg), 0), "70 -> 0");
            Check(Near(DataNeedsScoring.Conversation(230, mod, cfg), 228.57), "230 -> 228,57");
            // Quiz: 7 questões, 80..35 => min 245, max 560
            Check(Near(DataNeedsScoring.Quiz(560, cfg), 600), "560 -> 600");
            Check(Near(DataNeedsScoring.Quiz(245, cfg), 0), "245 -> 0");
            Check(DataNeedsScoring.QuizPoints(cfg, 1, true) == 80, "1ª tentativa 80");
            Check(DataNeedsScoring.QuizPoints(cfg, 2, true) == 65, "2ª tentativa 65");
            Check(DataNeedsScoring.QuizPoints(cfg, 3, true) == 50, "3ª tentativa 50");
            Check(DataNeedsScoring.QuizPoints(cfg, 3, false) == 35, "3 erros 35");

            // Sorteio: mesma seed = mesmo resultado, ids distintos, no máx. 2 por Data Need
            for (int seed = 1; seed <= 50; seed++)
            {
                var a = QuizDraw.Draw(bank, cfg, seed);
                var b = QuizDraw.Draw(bank, cfg, seed);
                if (a == null) { fails.Add($"sorteio seed {seed} nulo"); break; }
                Check(a.Count == cfg.questionsPerSession, $"seed {seed}: {cfg.questionsPerSession} questões");
                Check(a.Select(x => x.question_id + string.Join("", x.option_order))
                       .SequenceEqual(b.Select(x => x.question_id + string.Join("", x.option_order))), $"seed {seed}: reprodutível");
                Check(a.Select(x => x.question_id).Distinct().Count() == a.Count, $"seed {seed}: sem repetir");
                Check(a.GroupBy(x => x.data_need).All(g => g.Count() <= cfg.maxQuestionsPerDataNeed), $"seed {seed}: máx por Data Need");
                Check(a.All(x => x.option_order.Count == cfg.optionsPerQuestion), $"seed {seed}: 4 alternativas");
            }
            return Report(fails);
        }

        static bool Report(List<string> fails)
        {
            if (fails.Count == 0) { Debug.Log($"{Tag} SELFTEST_OK"); return true; }
            foreach (var f in fails.Distinct().Take(40)) Debug.LogError($"{Tag} SELFTEST_FAIL: {f}");
            return false;
        }
    }
}
