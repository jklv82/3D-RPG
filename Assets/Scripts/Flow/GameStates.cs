using System.Collections.Generic;
using System.Text;
using SquadLegends.Battle;
using SquadLegends.Battle.Stages;
using SquadLegends.Meta;
using SquadLegends.Presentation;
using SquadLegends.Services;
using SquadLegends.UI;
using UnityEngine;

namespace SquadLegends.Flow
{
    internal interface IGameState
    {
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }

    internal sealed class LobbyState : IGameState
    {
        private readonly GameFlow flow;

        public LobbyState(GameFlow flow) => this.flow = flow;

        public void Enter()
        {
            flow.BattleView.Clear();
            flow.Sounds.PlayLobbyMusic();
            int stageCount = flow.Config.StageTable.StageCount;
            flow.LobbyScreen.Show(flow.Progress, stageCount, flow.GoToFormation, flow.GoToGrowth, ChangeStage,
                ToggleSound);
            ShowIdleRewardIfAny();
        }

        public void Tick(float deltaTime) { }

        public void Exit() => flow.LobbyScreen.Hide();

        /// <summary>받지 않은 방치 보상이 있으면 팝업을 띄운다.</summary>
        public void ShowIdleRewardIfAny()
        {
            PlayerProgress progress = flow.Progress;
            if (progress.PendingIdleGold <= 0) return;

            float maxMinutes = flow.Config.IdleReward.MaxMinutes;
            flow.LobbyScreen.IdleRewardPopup.Show(progress.PendingIdleGold, progress.PendingIdleMinutes,
                progress.PendingIdleMinutes >= maxMinutes, ClaimIdleReward);
        }

        private void ClaimIdleReward()
        {
            float minutes = flow.Progress.PendingIdleMinutes;
            int gold = flow.Progress.ClaimIdleReward();
            flow.Save();
            flow.Sounds.Play(SoundId.Coins);
            flow.Analytics.LogEvent(AnalyticsEvents.IdleRewardClaim, new Dictionary<string, object>
            {
                { AnalyticsEvents.ParamGold, gold },
                { AnalyticsEvents.ParamMinutes, Mathf.RoundToInt(minutes) }
            });

            flow.LobbyScreen.IdleRewardPopup.Hide();
            flow.LobbyScreen.Refresh(flow.Progress, flow.Config.StageTable.StageCount);
        }

        private void ToggleSound()
        {
            flow.Progress.Muted = !flow.Progress.Muted;
            flow.Sounds.Muted = flow.Progress.Muted;
            flow.Save();
            flow.LobbyScreen.Refresh(flow.Progress, flow.Config.StageTable.StageCount);
        }

        private void ChangeStage(int delta)
        {
            int stageCount = flow.Config.StageTable.StageCount;
            flow.Progress.SelectStage(flow.Progress.CurrentStage + delta, stageCount);
            flow.LobbyScreen.Refresh(flow.Progress, stageCount);
        }
    }

    internal sealed class FormationState : IGameState
    {
        private readonly GameFlow flow;

        public FormationState(GameFlow flow) => this.flow = flow;

        public void Enter()
        {
            flow.FormationScreen.Show(flow.Config, flow.Growth, flow.Formation, flow.Progress.CurrentStage,
                flow.StartBattle, flow.GoToLobby);
        }

        public void Tick(float deltaTime) { }

        public void Exit()
        {
            flow.FormationScreen.Hide();
            flow.Save(); // 바꾼 편성을 남긴다
        }
    }

    /// <summary>
    /// 영웅 성장: 레벨업·장비 강화·장착 요청을 받아 적용하고, 바뀔 때마다 저장한다.
    /// "첫 레벨업까지 걸린 시간"(PRD 지표)을 처음 한 번만 남긴다.
    /// </summary>
    internal sealed class GrowthState : IGameState, UI.IGrowthCommands
    {
        private readonly GameFlow flow;

        public GrowthState(GameFlow flow) => this.flow = flow;

        public void Enter() => flow.GrowthScreen.Show(flow.Config, flow.Growth, flow.Progress, this, flow.GoToLobby);

        public void Tick(float deltaTime) { }

        public void Exit() => flow.GrowthScreen.Hide();

        public bool LevelUp(UnitData hero)
        {
            if (!flow.Growth.TryLevelUp(hero)) return false;

            int level = flow.Growth.LevelOf(hero);
            flow.Analytics.LogEvent(AnalyticsEvents.HeroLevelUp, new Dictionary<string, object>
            {
                { AnalyticsEvents.ParamHero, hero.Id },
                { AnalyticsEvents.ParamLevel, level }
            });

            if (flow.Progress.MarkFirstLevelUp())
            {
                double seconds = (System.DateTime.UtcNow - flow.Progress.FirstPlayUtc).TotalSeconds;
                flow.Analytics.LogEvent(AnalyticsEvents.FirstLevelUp, new Dictionary<string, object>
                {
                    { AnalyticsEvents.ParamSecondsSinceFirstPlay, Mathf.RoundToInt((float)seconds) }
                });
            }

            flow.Save();
            flow.Sounds.Play(SoundId.LevelUp);
            return true;
        }

        public bool Enhance(EquipmentItem item)
        {
            if (item == null || !flow.Growth.TryEnhance(item)) return false;

            flow.Analytics.LogEvent(AnalyticsEvents.EquipmentEnhance, new Dictionary<string, object>
            {
                { AnalyticsEvents.ParamGrade, item.Grade.ToString() },
                { AnalyticsEvents.ParamSlot, item.Slot.ToString() },
                { AnalyticsEvents.ParamEnhance, item.Enhance }
            });
            flow.Save();
            flow.Sounds.Play(SoundId.Enhance);
            return true;
        }

        public void Equip(UnitData hero, EquipmentItem item)
        {
            flow.Growth.Equip(hero, item);
            flow.Save();
            flow.Sounds.Play(SoundId.Equip);
        }
    }

    /// <summary>
    /// 전투: 스테이지를 만들어 돌리고, 궁극기 탭·배속·자동 궁극기 입력을 받아 전투에 전달한다.
    /// 궁극기를 플레이어가 눌렀는지 자동으로 나갔는지 세어서 분석 이벤트로 남긴다 (PRD: 궁극기 수동 사용률).
    /// </summary>
    internal sealed class BattleState : IGameState
    {
        private readonly GameFlow flow;
        private readonly BattleSounds battleSounds;
        private StageBattle stage;
        private float resultTimer;
        private bool manualCastPending;
        private int manualUltimates;
        private int autoUltimates;

        public BattleState(GameFlow flow)
        {
            this.flow = flow;
            battleSounds = new BattleSounds(flow.Sounds.Play);
        }

        private float Speed
        {
            get
            {
                float[] speeds = flow.Config.BattleSpeeds;
                return speeds.Length == 0 ? 1f : speeds[flow.Progress.BattleSpeedIndex % speeds.Length];
            }
        }

        public void Enter()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep; // 자동전투는 터치가 없어도 화면이 꺼지면 안 된다
            int stageNumber = flow.Progress.CurrentStage;
            StageDefinition definition = flow.Config.StageTable.Build(stageNumber);
            stage = new StageBattle(definition, flow.Formation.ToSpawnSpecs(flow.Growth.StatsOf), Random.Range(0, int.MaxValue),
                flow.Config.WaveBreakDuration);

            stage.Battle.Events.SkillCast += HandleSkillCast;
            flow.BattleView.Bind(stage.Battle);
            battleSounds.Bind(stage.Battle.Events, flow.BattleView);
            flow.Sounds.PlayBattleMusic();
            flow.BattleHud.Bind(stage, ActivateUltimate, CycleSpeed, ToggleAuto);
            stage.Start();

            for (int i = 0; i < stage.Heroes.Count; i++) stage.Heroes[i].AutoUltimate = flow.Progress.AutoUltimate;
            flow.BattleHud.BindHeroes();
            flow.BattleHud.SetSpeed(Speed);
            flow.BattleHud.SetAuto(flow.Progress.AutoUltimate);

            resultTimer = flow.Config.ResultDelay;
            manualUltimates = 0;
            autoUltimates = 0;

            flow.Analytics.LogEvent(AnalyticsEvents.StageStart, new Dictionary<string, object>
            {
                { AnalyticsEvents.ParamStage, stageNumber },
                { AnalyticsEvents.ParamParty, PartyNames() }
            });
        }

        public void Tick(float deltaTime)
        {
            flow.BattleView.BattleSpeed = Speed;
            stage.Tick(deltaTime * Speed);
            if (!stage.IsFinished) return;

            // 마지막 일격과 사망 연출을 잠깐 보여준 뒤 결과로 넘어간다.
            resultTimer -= deltaTime;
            if (resultTimer <= 0f) Finish();
        }

        public void Exit()
        {
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            if (stage != null) stage.Battle.Events.SkillCast -= HandleSkillCast;
            battleSounds.Unbind();
            stage = null;
            flow.BattleHud.Hide();
            // 전장(BattleView)은 결과 화면 뒤에 남겨 두고, 다음 전투나 로비에서 정리한다.
        }

        private void Finish()
        {
            PlayerProgress progress = flow.Progress;
            int gold = stage.RewardGold();
            progress.AddGold(gold);
            bool newRecord = stage.IsCleared && progress.RecordClear(stage.Stage.StageNumber);
            EquipmentItem drop = stage.IsCleared ? flow.Growth.RollDrop(stage.Stage.StageNumber, flow.DropRandom) : null;
            if (drop != null)
            {
                flow.Analytics.LogEvent(AnalyticsEvents.EquipmentDrop, new Dictionary<string, object>
                {
                    { AnalyticsEvents.ParamStage, stage.Stage.StageNumber },
                    { AnalyticsEvents.ParamGrade, drop.Grade.ToString() },
                    { AnalyticsEvents.ParamSlot, drop.Slot.ToString() }
                });
            }
            flow.Save();

            var result = new StageResult(stage.Stage.StageNumber, stage.IsCleared, stage.WavesCleared, stage.WaveCount,
                gold, stage.ElapsedTime, newRecord, manualUltimates, autoUltimates, drop);

            flow.Analytics.LogEvent(AnalyticsEvents.StageEnd, new Dictionary<string, object>
            {
                { AnalyticsEvents.ParamStage, result.StageNumber },
                { AnalyticsEvents.ParamResult, result.Cleared ? "clear" : "fail" },
                { AnalyticsEvents.ParamDuration, Mathf.RoundToInt(result.Duration) },
                { AnalyticsEvents.ParamWavesCleared, result.WavesCleared },
                { AnalyticsEvents.ParamManualUltimates, manualUltimates },
                { AnalyticsEvents.ParamAutoUltimates, autoUltimates }
            });

            flow.ShowResult(result);
        }

        private void ActivateUltimate(int heroIndex)
        {
            if (stage == null || heroIndex >= stage.Heroes.Count) return;

            manualCastPending = true;
            stage.Battle.TryActivateUltimate(stage.Heroes[heroIndex]);
            manualCastPending = false;
        }

        private void HandleSkillCast(SkillCastEvent cast)
        {
            if (!cast.IsUltimate || cast.Caster.Team != Team.Hero) return;

            if (manualCastPending) manualUltimates++;
            else autoUltimates++;

            flow.Analytics.LogEvent(AnalyticsEvents.UltimateUsed, new Dictionary<string, object>
            {
                { AnalyticsEvents.ParamStage, stage.Stage.StageNumber },
                { AnalyticsEvents.ParamHero, cast.Caster.Name },
                { AnalyticsEvents.ParamManual, manualCastPending }
            });
        }

        private void CycleSpeed()
        {
            flow.Progress.BattleSpeedIndex = (flow.Progress.BattleSpeedIndex + 1) % Mathf.Max(1, flow.Config.BattleSpeeds.Length);
            flow.BattleHud.SetSpeed(Speed);
        }

        private void ToggleAuto()
        {
            bool auto = !flow.Progress.AutoUltimate;
            flow.Progress.AutoUltimate = auto;
            for (int i = 0; i < stage.Heroes.Count; i++) stage.Heroes[i].AutoUltimate = auto;
            flow.BattleHud.SetAuto(auto);
        }

        private string PartyNames()
        {
            var builder = new StringBuilder();
            for (int i = 0; i < stage.Heroes.Count; i++)
            {
                if (i > 0) builder.Append('+');
                builder.Append(stage.Heroes[i].Name);
            }
            return builder.ToString();
        }
    }

    internal sealed class ResultState : IGameState
    {
        private const string AdPlacement = "result_double";
        private const int AdRewardMultiplier = 2;

        private readonly GameFlow flow;
        private StageResult result;
        private AdRewardOffer adOffer;
        private AdButtonState shownAdState;

        public ResultState(GameFlow flow) => this.flow = flow;

        public void SetResult(in StageResult stageResult) => result = stageResult;

        public void Enter()
        {
            int stageCount = flow.Config.StageTable.StageCount;
            bool hasNext = result.StageNumber < stageCount;
            adOffer = new AdRewardOffer(result.Gold, AdRewardMultiplier);
            flow.ResultScreen.Show(result, flow.Config.EquipmentTable, hasNext, GoNext, Retry, flow.GoToLobby,
                WatchAd, adOffer.BonusGold);
            shownAdState = AdButtonState.Hidden;
            RefreshAdButton();

            flow.Sounds.StopMusic(); // 승패 음악과 배경음이 겹치지 않게
            flow.Sounds.Play(result.Cleared ? SoundId.Win : SoundId.Lose);
        }

        /// <summary>광고 준비 상태는 SDK가 비동기로 바꾸므로 매 프레임 확인하고, 바뀔 때만 화면에 알린다.</summary>
        public void Tick(float deltaTime) => RefreshAdButton();

        public void Exit()
        {
            adOffer = null; // 광고를 보는 중에 나가도 보상은 지급하되, 사라진 화면은 건드리지 않게
            flow.ResultScreen.Hide();
        }

        private void RefreshAdButton()
        {
            AdButtonState state =
                adOffer.IsClaimed ? AdButtonState.Claimed :
                !adOffer.IsAvailable ? AdButtonState.Hidden :
                adOffer.InProgress ? AdButtonState.Watching :
                flow.Ads.IsRewardedReady ? AdButtonState.Ready : AdButtonState.Loading;

            if (state == shownAdState) return;
            shownAdState = state;
            flow.ResultScreen.SetAdButton(state);
        }

        private void WatchAd()
        {
            AdRewardOffer offer = adOffer;
            if (offer == null || !offer.TryBegin()) return;

            flow.Analytics.LogEvent(AnalyticsEvents.AdRewardStart, new Dictionary<string, object>
            {
                { AnalyticsEvents.ParamPlacement, AdPlacement },
                { AnalyticsEvents.ParamStage, result.StageNumber }
            });
            RefreshAdButton();
            flow.Ads.ShowRewarded(AdPlacement, adResult => OnAdFinished(offer, adResult));
        }

        private void OnAdFinished(AdRewardOffer offer, AdResult adResult)
        {
            int bonus = offer.Complete(adResult);
            flow.Analytics.LogEvent(AnalyticsEvents.AdRewardEnd, new Dictionary<string, object>
            {
                { AnalyticsEvents.ParamPlacement, AdPlacement },
                { AnalyticsEvents.ParamResult, adResult.ToString().ToLowerInvariant() },
                { AnalyticsEvents.ParamGold, bonus }
            });

            if (bonus > 0)
            {
                flow.Progress.AddGold(bonus);
                flow.Save(); // 광고를 본 직후 앱이 꺼져도 보상이 남게
            }

            if (bonus > 0) flow.Sounds.Play(SoundId.Coins);
            if (offer != adOffer) return; // 이미 다른 화면으로 넘어감
            if (bonus > 0) flow.ResultScreen.PlayBonusGold(offer.BaseGold, offer.BaseGold + bonus);
            RefreshAdButton();
        }

        private void GoNext()
        {
            flow.Progress.SelectStage(result.StageNumber + 1, flow.Config.StageTable.StageCount);
            flow.StartBattle();
        }

        private void Retry()
        {
            flow.Analytics.LogEvent(AnalyticsEvents.StageRetry, new Dictionary<string, object>
            {
                { AnalyticsEvents.ParamStage, result.StageNumber }
            });
            flow.Progress.SelectStage(result.StageNumber, flow.Config.StageTable.StageCount);
            flow.StartBattle();
        }
    }
}
