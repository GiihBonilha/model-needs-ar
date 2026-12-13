using UnityEngine;

namespace RE4AI.DataNeeds
{
    /// <summary>
    /// Opcional: coloque no personagem 3D da cena ARScene_DataNeeds para dizer quem ele é
    /// (speakerId = "cliente" ou "marina"). Sem este componente, a reunião procura pelo nome do
    /// objeto: "Gerente" = Cliente, "Cliente" ou "Marina" = Marina.
    /// O Animator do personagem (ou de um filho) recebe o trigger "PlayTalking" quando ele fala.
    /// </summary>
    public class DataNeedsSpeaker : MonoBehaviour
    {
        public string speakerId = "cliente";
        public Animator animator;
    }
}
