using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using ProceduralHappy.Combat;
using ProceduralHappy.Gear;
using ProceduralHappy.Level;
using ProceduralHappy.Net;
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

        /// <summary>No PvP a vitória vem de ser o último de pé, não de limpar a fase.</summary>
        public void DeclareVictory() => Finish(GameResult.Victory);

        public void DeclareDefeat() => Finish(GameResult.Defeat);

        private void OnPlayerDied()
        {
            // online morrer é só voltar ao lobby; quem encerra a partida é o placar
            if (!NetSession.IsOnline)
            {
                Finish(GameResult.Defeat);
            }
        }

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
                GameStats.AddVictory();
                StoreCarriedWeapons();
            }
            else
            {
                GameStats.AddDeath();

                // Morrer custa. É o contrapeso de a vitória acrescentar — sem isso, tentar
                // de novo nunca teria preço.
                // no PvP o equipamento é só a escolha do arsenal: perder a luta não custa item
                LastRunLoss.Value = NetSession.IsOnline ? null : LoseOneCarriedItem();
            }

            StartCoroutine(ReturnToMenu());
        }

        /// <summary>
        /// Tira UM dos itens que foram LEVADOS para esta fase — nunca algo que ficou
        /// guardado em casa. Só se arrisca o que se leva, e é isso que dá sentido a montar
        /// o set no arsenal: levar a arma boa passa a ser uma aposta, não uma escolha óbvia.
        ///
        /// Devolve o nome do que se perdeu, ou null quando não havia o que perder. Os
        /// cofres recusam tirar o último item de cada tipo, então o jogador nunca sai daqui
        /// sem arma ou sem armadura.
        /// </summary>
        private string LoseOneCarriedItem()
        {
            if (level.Player == null)
            {
                return null;
            }

            var weapons = new List<WeaponDefinition>();
            if (level.Player.TryGetComponent(out IWeaponHolder holder))
            {
                foreach (WeaponDefinition weapon in holder.Loadout)
                {
                    // Espaços que o jogador deixou vazios não entram: não se perde o que
                    // não se levou.
                    if (weapon != null)
                    {
                        weapons.Add(weapon);
                    }
                }
            }

            ArmorDefinition armor = level.Player.TryGetComponent(out Armor worn) ? worn.Current : null;

            // Uma entrada por item levado; a armadura é a última. Sorteados sem repetição,
            // porque uma remoção pode ser recusada (item que virou o último do acervo) e aí
            // a vez tem que passar para outro item, não voltar para o mesmo.
            int total = weapons.Count + (armor != null ? 1 : 0);
            var order = new List<int>(total);

            for (int i = 0; i < total; i++)
            {
                order.Add(i);
            }

            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            foreach (int index in order)
            {
                if (index < weapons.Count)
                {
                    if (WeaponVault.Remove(weapons[index]))
                    {
                        return weapons[index].DisplayName;
                    }
                }
                else if (ArmorVault.Remove(armor))
                {
                    return armor.DisplayName;
                }
            }

            return null;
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
