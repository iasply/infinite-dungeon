using System;

namespace ProceduralHappy.Gear
{
    /// <summary>
    /// Canal por onde as coisas interagíveis avisam que o jogador chegou ou saiu.
    ///
    /// Estático porque elas nascem DEPOIS de quem escuta — o item cai quando um inimigo
    /// morre, a saída abre quando o andar acaba, e o jogador existe desde o começo. Não
    /// haveria como se inscrever numa instância que ainda não existe. Um canal só, em vez
    /// de um por tipo, é o que deixa quem escuta sem saber quantos tipos existem.
    /// </summary>
    public static class InteractionChannel
    {
        public static event Action<IInteractable> PlayerEntered;

        public static event Action<IInteractable> PlayerExited;

        public static void RaiseEntered(IInteractable target) => PlayerEntered?.Invoke(target);

        public static void RaiseExited(IInteractable target) => PlayerExited?.Invoke(target);
    }
}
