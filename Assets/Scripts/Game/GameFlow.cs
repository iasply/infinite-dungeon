using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using ProceduralHappy.Combat;
using ProceduralHappy.Gear;
using ProceduralHappy.Level;
using ProceduralHappy.Weapons;

namespace ProceduralHappy.Game
{
    /// <summary>
    /// Decide quando a partida acaba e devolve o jogador ao menu. Não tem lógica de
    /// gameplay nenhuma: só escuta dois eventos — o jogador morreu
    /// (<see cref="Health.Died"/>) e a última sala da fase foi limpa
    /// (<see cref="LevelRuntime.LevelCompleted"/>).
    /// </summary>
    [RequireComponent(typeof(LevelRuntime))]
    public class GameFlow : MonoBehaviour
    {
        [Tooltip("Segundos entre o fim da partida e a volta ao menu.")]
        [SerializeField] private float returnToMenuDelay = 1.2f;

        private LevelRuntime level;
        private Health playerHealth;
        private bool finished;

        private void Awake()
        {
            level = GetComponent<LevelRuntime>();

            if (level.Player != null)
            {
                playerHealth = level.Player.GetComponent<Health>();
            }
        }

        private void OnEnable()
        {
            level.LevelCompleted += OnLevelCompleted;

            if (playerHealth != null)
            {
                playerHealth.Died += OnPlayerDied;
            }
        }

        private void OnDisable()
        {
            level.LevelCompleted -= OnLevelCompleted;

            if (playerHealth != null)
            {
                playerHealth.Died -= OnPlayerDied;
            }
        }

        private void OnPlayerDied() => Finish(GameResult.Defeat);

        private void OnLevelCompleted() => Finish(GameResult.Victory);

        private void Finish(GameResult result)
        {
            if (finished)
            {
                return; // morrer e limpar a sala no mesmo frame não pode virar duas trocas de cena
            }

            finished = true;
            LastGameResult.Value = result;

            if (result == GameResult.Victory)
            {
                StoreCarriedWeapons();
            }
            else
            {
                // Morrer custa: uma arma do acervo se perde. É o contrapeso de a vitória
                // acrescentar — sem isso, tentar de novo nunca teria preço.
                LastRunLoss.Value = WeaponVault.RemoveRandom();
            }

            StartCoroutine(ReturnToMenu());
        }

        /// <summary>
        /// Só quem chega ao fim do andar leva as armas embora — morrer não guarda nada.
        /// Passa por IWeaponHolder e não pelo PlayerCombat: o fluxo de jogo não precisa
        /// conhecer o componente de combate do jogador pra saber o que ele carregava.
        /// </summary>
        private void StoreCarriedWeapons()
        {
            if (level.Player == null || !level.Player.TryGetComponent(out IWeaponHolder holder))
            {
                return;
            }

            LastRunSpoils.Value = WeaponVault.Store(holder.Loadout);

            // a armadura vestida vem junto — mesma regra das armas
            var worn = level.Player.GetComponent<Armor>();
            if (worn != null)
            {
                ArmorVault.Store(worn.Current);
            }
        }

        private IEnumerator ReturnToMenu()
        {
            if (returnToMenuDelay > 0f)
            {
                yield return new WaitForSeconds(returnToMenuDelay);
            }

            SceneManager.LoadScene(GameScenes.MainMenu);
        }
    }
}
