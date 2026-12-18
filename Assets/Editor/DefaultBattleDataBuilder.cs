using System.IO;
using SquadLegends.Battle;
using SquadLegends.Battle.Buffs;
using SquadLegends.Battle.Effects;
using SquadLegends.Battle.Skills;
using SquadLegends.Battle.Stages;
using SquadLegends.Battle.Stats;
using SquadLegends.Meta;
using SquadLegends.Battle.Targeting;
using UnityEditor;
using UnityEngine;

namespace SquadLegends.Editor
{
    /// <summary>
    /// 영웅 4명·몬스터 3종과 스킬의 초기 데이터 에셋을 만든다.
    /// 이미 있는 에셋은 건드리지 않는다: 여기 숫자는 처음 한 번 쓰는 출발값이고, 이후 밸런스 조정은 에셋에서 한다.
    /// (에셋을 지우고 다시 실행하면 출발값으로 되돌릴 수 있다.)
    /// </summary>
    public static class DefaultBattleDataBuilder
    {
        private const string HeroFolder = "Assets/Data/Heroes";
        private const string MonsterFolder = "Assets/Data/Monsters";
        private const string SkillFolder = "Assets/Data/Skills";

        private static int created;
        private static int skipped;

        [MenuItem("Squad Legends/초기 전투 데이터 만들기 (없는 것만)")]
        public static void BuildMissing()
        {
            created = 0;
            skipped = 0;

            UnitData[] heroes = BuildHeroes();
            MonsterSet monsters = BuildMonsters();
            UnitData golem = BuildGolem();
            StageTable stageTable = BuildStageTable(monsters, golem);
            EquipmentTable equipment = Save("Assets/Data", "EquipmentTable", EquipmentTable.CreateDefault());
            BuildGameConfig(heroes, stageTable);
            ConnectEquipment(equipment);

            AssetDatabase.SaveAssets();
            Debug.Log($"[초기 전투 데이터] 새로 만듦 {created}개, 이미 있어서 건너뜀 {skipped}개");
        }

        private struct MonsterSet
        {
            public UnitData Melee;
            public UnitData Ranged;
            public UnitData Bomber;
        }

        private static UnitData[] BuildHeroes()
        {
            // 전사: 앞줄 탱커
            SkillData taunt = Skill("Warrior_Taunt", SkillData.Create("도발",
                new IEffect[]
                {
                    new ApplyBuffEffect(new BuffDefinition("taunt", 3f, taunt: true))
                },
                cooldown: 8f, targetRule: SkillTargetRule.Self, shape: AreaShape.Circle, center: AreaCenter.Caster,
                radius: 4f, description: "주변 적이 3초 동안 전사만 공격한다."));

            SkillData whirlwind = Skill("Warrior_Whirlwind", SkillData.Create("회전 베기",
                new IEffect[]
                {
                    new DamageEffect(2.5f),
                    new ApplyBuffEffect(new BuffDefinition("stun", 1.5f, stun: true)),
                    new KnockbackEffect(1f)
                },
                targetRule: SkillTargetRule.Self, shape: AreaShape.Circle, center: AreaCenter.Caster,
                radius: 2.5f, description: "주변 적에게 큰 피해를 주고 1.5초 기절시키며 밀어낸다."));

            UnitData warrior = Unit(HeroFolder, "Warrior", "전사",
                new UnitStats(1000f, 20f, 1.2f, 1f, 3.2f, defense: 60f, critChance: 0.05f, bodyRadius: 0.55f),
                FormationRow.Front, TargetRule.Nearest, taunt, whirlwind, role: "앞줄 탱커 · 적을 끌어모은다");

            // 궁수: 뒷줄 단일 딜러
            SkillData piercing = Skill("Archer_PiercingArrow", SkillData.Create("관통 화살",
                new IEffect[] { new DamageEffect(2f) },
                cooldown: 6f, targetRule: SkillTargetRule.CurrentTarget, castRange: 7f, shape: AreaShape.Line,
                lineLength: 9f, lineWidth: 1f, description: "일직선 위의 적을 모두 꿰뚫는다."));

            SkillData arrowRain = Skill("Archer_ArrowRain", SkillData.Create("화살비",
                new IEffect[] { new DamageEffect(0.8f) },
                targetRule: SkillTargetRule.CurrentTarget, castRange: 8f, shape: AreaShape.Circle, radius: 3f,
                hitCount: 6, hitInterval: 0.4f, description: "넓은 범위에 화살을 6번 퍼붓는다."));

            UnitData archer = Unit(HeroFolder, "Archer", "궁수",
                new UnitStats(300f, 28f, 6f, 0.8f, 3f, defense: 10f, critChance: 0.2f, critMultiplier: 1.8f),
                FormationRow.Back, TargetRule.LowestHp, piercing, arrowRain, role: "뒷줄 딜러 · 약한 적부터 마무리");

            // 힐러: 뒷줄 회복
            SkillData heal = Skill("Healer_Heal", SkillData.Create("치유",
                new IEffect[] { new HealEffect(2f) },
                cooldown: 5f, targetRule: SkillTargetRule.LowestHpAlly, castRange: 8f, affects: SkillTeam.Allies,
                description: "체력 비율이 가장 낮은 아군을 회복한다."));

            SkillData sanctuary = Skill("Healer_Sanctuary", SkillData.Create("성역",
                new IEffect[]
                {
                    new HealEffect(2.5f),
                    new ApplyBuffEffect(new BuffDefinition("sanctuary", 6f,
                        modifiers: new[] { new StatModifierSpec(StatType.Defense, ModifierType.Flat, 40f) }))
                },
                targetRule: SkillTargetRule.Self, affects: SkillTeam.Allies, shape: AreaShape.WholeTeam,
                description: "아군 전체를 회복하고 6초 동안 방어력을 올린다."));

            UnitData healer = Unit(HeroFolder, "Healer", "힐러",
                new UnitStats(320f, 15f, 5f, 1.2f, 3f, defense: 10f),
                FormationRow.Back, TargetRule.Nearest, heal, sanctuary, role: "뒷줄 회복 · 웨이브를 버티게 한다");

            // 마법사: 뒷줄 범위 딜러
            SkillData fireball = Skill("Mage_Fireball", SkillData.Create("화염구",
                new IEffect[] { new DamageEffect(1.6f) },
                cooldown: 5f, targetRule: SkillTargetRule.CurrentTarget, castRange: 6f, shape: AreaShape.Circle,
                radius: 1.8f, description: "착탄 지점 주변에 피해를 준다."));

            SkillData meteor = Skill("Mage_Meteor", SkillData.Create("운석",
                new IEffect[] { new DamageEffect(4f) },
                targetRule: SkillTargetRule.CurrentTarget, castRange: 8f, shape: AreaShape.Circle, radius: 3.5f,
                delay: 1.2f, description: "1.2초 뒤 넓은 범위에 운석이 떨어진다."));

            UnitData mage = Unit(HeroFolder, "Mage", "마법사",
                new UnitStats(280f, 32f, 5.5f, 1.5f, 3f, defense: 5f, critChance: 0.1f),
                FormationRow.Back, TargetRule.Nearest, fireball, meteor, role: "뒷줄 범위 딜러 · 몰린 적을 쓸어낸다");

            return new[] { warrior, archer, healer, mage };
        }

        private static MonsterSet BuildMonsters()
        {
            var set = new MonsterSet();
            set.Melee = Unit(MonsterFolder, "MeleeGrunt", "근접병",
                new UnitStats(80f, 10f, 1f, 1.2f, 2.6f, defense: 5f),
                FormationRow.Front, TargetRule.Nearest);

            set.Ranged = Unit(MonsterFolder, "RangedGrunt", "원거리병",
                new UnitStats(55f, 9f, 5f, 1.6f, 2.4f),
                FormationRow.Back, TargetRule.BackRowFirst);

            SkillData explode = Skill("Bomber_Explode", SkillData.Create("자폭",
                new IEffect[] { new DamageEffect(3.5f), new SacrificeCasterEffect() },
                cooldown: 0f, targetRule: SkillTargetRule.Self, shape: AreaShape.Circle, center: AreaCenter.Caster,
                radius: 1.6f, description: "영웅에게 닿으면 주변에 폭발 피해를 주고 사라진다."));

            set.Bomber = Unit(MonsterFolder, "Bomber", "자폭병",
                new UnitStats(40f, 12f, 0.5f, 2f, 4.2f, bodyRadius: 0.45f),
                FormationRow.Front, TargetRule.Nearest, explode);
            return set;
        }

        /// <summary>보스 해골 대장(에셋 이름은 Golem): 내려찍기 → 돌 던지기 → 대지 진동 순환, 체력 50%에서 분노.</summary>
        private static UnitData BuildGolem()
        {
            SkillData slam = Skill("Golem_Slam", SkillData.Create("내려찍기",
                new IEffect[]
                {
                    new DamageEffect(2.5f),
                    new ApplyBuffEffect(new BuffDefinition("stun", 1f, stun: true))
                },
                targetRule: SkillTargetRule.CurrentTarget, castRange: 3f, shape: AreaShape.Circle, radius: 2.5f,
                delay: 1.2f, description: "1.2초 뒤 대상 주변을 내려찍어 기절시킨다."));

            SkillData rock = Skill("Golem_RockThrow", SkillData.Create("돌 던지기",
                new IEffect[] { new DamageEffect(2f) },
                targetRule: SkillTargetRule.BackRowEnemy, castRange: 14f, shape: AreaShape.Circle, radius: 1.8f,
                delay: 1f, description: "뒷줄 영웅에게 1초 뒤 바위가 떨어진다."));

            SkillData quake = Skill("Golem_Quake", SkillData.Create("대지 진동",
                new IEffect[] { new DamageEffect(1.5f), new KnockbackEffect(2f) },
                targetRule: SkillTargetRule.Self, shape: AreaShape.Circle, center: AreaCenter.Caster, radius: 5f,
                delay: 1.5f, description: "1.5초 뒤 주변 넓은 범위에 피해를 주고 밀어낸다."));

            var behaviour = new BossBehaviour(
                new[] { slam, rock, quake }, patternInterval: 4f, enrageHpRatio: 0.5f,
                new BuffDefinition("enrage", 9999f, modifiers: new[]
                {
                    new StatModifierSpec(StatType.Attack, ModifierType.PercentMult, 0.4f),
                    new StatModifierSpec(StatType.AttackInterval, ModifierType.PercentAdd, -0.3f)
                }),
                enragedIntervalScale: 0.6f);

            return Unit(MonsterFolder, "Golem", "해골 대장",
                new UnitStats(1600f, 28f, 1.8f, 2f, 1.6f, defense: 40f, bodyRadius: 1.2f),
                FormationRow.Front, TargetRule.Nearest, boss: behaviour);
        }

        private static StageTable BuildStageTable(MonsterSet m, UnitData boss)
        {
            StageTable.WaveEntry Entry(UnitData monster, int count, float perStage)
                => new StageTable.WaveEntry { monster = monster, baseCount = count, extraPerStage = perStage };

            var waves = new[]
            {
                new StageTable.WaveTemplate { entries = new[] { Entry(m.Melee, 3, 0.18f) } },
                new StageTable.WaveTemplate { entries = new[] { Entry(m.Melee, 2, 0.15f), Entry(m.Ranged, 2, 0.12f) } },
                new StageTable.WaveTemplate { entries = new[] { Entry(m.Melee, 2, 0.15f), Entry(m.Ranged, 1, 0.12f), Entry(m.Bomber, 2, 0.12f) } }
            };

            return Save("Assets/Data/Stages", "StageTable", StageTable.Create(waves, boss,
                monsterHpGrowth: 0.18f, monsterAttackGrowth: 0.145f, bossHpGrowth: 0.15f, bossAttackGrowth: 0.13f,
                baseClearGold: 160, clearGoldGrowth: 0.12f, defeatRewardRatio: 0.4f));
        }

        private static void BuildGameConfig(UnitData[] heroes, StageTable stageTable)
        {
            string path = "Assets/Data/GameConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<GameConfig>(path) != null)
            {
                skipped++;
                return;
            }

            var config = ScriptableObject.CreateInstance<GameConfig>();
            AssetDatabase.CreateAsset(config, path);
            var serialized = new SerializedObject(config);
            SerializedProperty roster = serialized.FindProperty("heroRoster");
            roster.arraySize = heroes.Length;
            for (int i = 0; i < heroes.Length; i++) roster.GetArrayElementAtIndex(i).objectReferenceValue = heroes[i];
            serialized.FindProperty("stageTable").objectReferenceValue = stageTable;
            serialized.FindProperty("equipmentTable").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<EquipmentTable>("Assets/Data/EquipmentTable.asset");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            created++;
        }

        /// <summary>이미 있는 GameConfig에도 장비 표가 비어 있으면 연결한다 (4단계에서 추가된 필드).</summary>
        private static void ConnectEquipment(EquipmentTable equipment)
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            if (config == null) return;

            var serialized = new SerializedObject(config);
            SerializedProperty property = serialized.FindProperty("equipmentTable");
            if (property.objectReferenceValue != null) return;

            property.objectReferenceValue = equipment;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static SkillData Skill(string fileName, SkillData skill)
            => Save(SkillFolder, fileName, skill);

        private static UnitData Unit(string folder, string fileName, string displayName, UnitStats stats,
            FormationRow row, TargetRule rule, SkillData skill = null, SkillData ultimate = null,
            BossBehaviour boss = null, string role = "")
            => Save(folder, fileName, UnitData.Create(displayName, stats, row, rule, skill, ultimate, boss, role));

        /// <returns>저장된 에셋 (이미 있으면 기존 에셋)</returns>
        private static T Save<T>(string folder, string fileName, T asset) where T : ScriptableObject
        {
            string path = $"{folder}/{fileName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                Object.DestroyImmediate(asset);
                skipped++;
                return existing;
            }

            Directory.CreateDirectory(folder);
            AssetDatabase.CreateAsset(asset, path);
            created++;
            return asset;
        }
    }
}
