using TMPro;
using UnityEngine;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Fontes e imagens usadas pelas telas do Data Needs. O arquivo fica em
    /// Assets/Resources/DataNeeds/DataNeedsTheme.asset e é criado pelo menu
    /// RE4AI > Data Needs > Configurar cenas do Data Needs. Pode trocar as imagens pelo Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "RE4AI/Data Needs Theme", fileName = "DataNeedsTheme")]
    public class DataNeedsTheme : ScriptableObject
    {
        public TMP_FontAsset regularFont;
        public TMP_FontAsset boldFont;
        public Sprite mascot;
        public Sprite avatarCliente;
        public Sprite avatarMarina;
        public Sprite logo;
        public Sprite missionImage; // mesma imagem do card da Missão 2
        public Sprite trophy;       // resultado final

        static DataNeedsTheme cached;
        static bool tried;

        public static DataNeedsTheme Get()
        {
            if (!tried)
            {
                tried = true;
                cached = Resources.Load<DataNeedsTheme>("DataNeeds/DataNeedsTheme");
                if (cached == null)
                    Debug.LogWarning("[DataNeeds] DataNeedsTheme não encontrado; usando fonte padrão. Rode RE4AI > Data Needs > Configurar cenas do Data Needs.");
            }
            return cached;
        }
    }
}
