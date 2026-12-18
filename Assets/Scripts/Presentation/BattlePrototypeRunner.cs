using System;
using System.Collections.Generic;
using SquadLegends.Battle;
using SquadLegends.Battle.Stages;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SquadLegends.Presentation
{
    /// <summary>
    /// 전투 실험용 씬(BattlePrototype) 진행기. 게임 흐름 없이 파티와 몬스터를 바로 붙여서
    /// 스킬·밸런스를 눈으로 확인한다. 실제 게임은 Main 씬의 GameFlow가 진행한다.
    ///
    /// 조작: 1·2·3 = 해당 영웅 궁극기, A = 자동 궁극기 켜기/끄기, R = 다시 시작
    /// </summary>
    [RequireComponent(typeof(BattleView))]
    public sealed class BattlePrototypeRunner : MonoBehaviour
    {
        [Serializable]
        private struct MonsterGroup
        {
            public UnitData data;
            [Min(0)] public int count;
        }

        [Header("편성 (최대 3명, 데이터의 앞줄·뒷줄 설정을 따른다)")]
        [SerializeField] private UnitData[] party = Array.Empty<UnitData>();
        [SerializeField] private MonsterGroup[] monsters = Array.Empty<MonsterGroup>();

        [Header("진행")]
        [SerializeField] private int randomSeed = 1;
        [Tooltip("전투 배속 (1 = 기본)")]
        [SerializeField, Range(0.25f, 4f)] private float battleSpeed = 1f;
        [SerializeField] private bool autoUltimate = true;

        private readonly List<BattleUnit> heroes = new List<BattleUnit>();
        private BattleView view;
        private BattleManager battle;

        private void Awake() => view = GetComponent<BattleView>();

        private void Start() => StartBattle();

        private void Update()
        {
            HandleInput();
            view.BattleSpeed = battleSpeed;
            battle?.Tick(Time.deltaTime * battleSpeed);
        }

        private void HandleInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.rKey.wasPressedThisFrame) StartBattle();
            if (battle == null) return;

            if (keyboard.digit1Key.wasPressedThisFrame) ActivateUltimate(0);
            if (keyboard.digit2Key.wasPressedThisFrame) ActivateUltimate(1);
            if (keyboard.digit3Key.wasPressedThisFrame) ActivateUltimate(2);

            if (keyboard.aKey.wasPressedThisFrame)
            {
                autoUltimate = !autoUltimate;
                for (int i = 0; i < heroes.Count; i++) heroes[i].AutoUltimate = autoUltimate;
                Debug.Log($"[BattlePrototype] 자동 궁극기 {(autoUltimate ? "켜짐" : "꺼짐")}");
            }
        }

        private void ActivateUltimate(int heroIndex)
        {
            if (heroIndex >= heroes.Count) return;

            BattleUnit hero = heroes[heroIndex];
            if (!battle.TryActivateUltimate(hero))
            {
                Debug.Log($"[BattlePrototype] {hero.Name} 궁극기 불가 (게이지 {hero.UltimateGaugeRatio:P0})");
            }
        }

        private void StartBattle()
        {
            if (party.Length == 0 || monsters.Length == 0)
            {
                Debug.LogError("[BattlePrototype] party와 monsters를 인스펙터에 연결해야 한다.", this);
                enabled = false;
                return;
            }

            if (battle != null) battle.Events.BattleEnded -= HandleBattleEnded;
            heroes.Clear();

            battle = new BattleManager(randomSeed);
            battle.Events.BattleEnded += HandleBattleEnded;
            view.Bind(battle);

            SpawnParty();
            SpawnMonsters();
        }

        private void SpawnParty()
        {
            int count = Mathf.Min(3, party.Length);
            int frontCount = 0;
            for (int i = 0; i < count; i++)
            {
                if (party[i] != null && party[i].PreferredRow == FormationRow.Front) frontCount++;
            }

            int frontIndex = 0;
            int backIndex = 0;
            for (int i = 0; i < count; i++)
            {
                UnitData data = party[i];
                if (data == null) continue;

                FormationRow row = data.PreferredRow;
                Vector3 position = row == FormationRow.Front
                    ? FormationLayout.HeroPosition(row, frontIndex++, frontCount)
                    : FormationLayout.HeroPosition(row, backIndex++, count - frontCount);

                BattleUnit hero = battle.Spawn(data, Team.Hero, position);
                hero.AutoUltimate = autoUltimate;
                heroes.Add(hero);
            }
        }

        private void SpawnMonsters()
        {
            int total = 0;
            for (int g = 0; g < monsters.Length; g++) total += monsters[g].data != null ? monsters[g].count : 0;

            int index = 0;
            for (int g = 0; g < monsters.Length; g++)
            {
                if (monsters[g].data == null) continue;

                for (int n = 0; n < monsters[g].count; n++, index++)
                {
                    Vector3 position = FormationLayout.MonsterPosition(index, total, FormationLayout.HeroFrontZ, 0f);
                    battle.Spawn(monsters[g].data, Team.Monster, position);
                }
            }
        }

        private void HandleBattleEnded(Team winner)
        {
            string result = winner == Team.Hero ? "승리" : "패배";
            Debug.Log($"[BattlePrototype] 전투 종료: {result} ({battle.ElapsedTime:0.0}초). R 키로 다시 시작.");
        }
    }
}
