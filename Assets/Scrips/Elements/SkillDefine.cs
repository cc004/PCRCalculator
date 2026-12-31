using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elements
{
    public static class SkillDefine
    {
        public const int FREE_SKILL_SLOT_NUM = 3;
        public const int ACTION_VALUE4_RARITY_ID = 100;
        public const int UPGRADE_SKILL_NUM = 10;
        private const float NO_DISPLAY = 0.0f;
        private const float NO_VALUE_DISPLAY = -1f;

        public const int LOCKED_SKILL_LV = 0;
        public const string SKILL_TEXTICON_UNIONBURST = "common_unit_skill_icon_unionburst";
        public const string SKILL_TEXTICON_SKILL = "common_unit_skill_icon_skill";
        public const string SKILL_TEXTICON_EXSKILL = "common_unit_skill_icon_exskill";
        public const string SKILL_TEXTICON_EXEQUIP_SKILL = "common_texticon_skill_yellow";

        public enum eSkillEvolutionType
        {
          NORMAL = 0,
          EVOLUTION = 1,
          REVOLUTION = 2,
        }


        public static readonly List<eActionType> TALENT_CONSIDER_DAMAGE_ACTION = new List<eActionType>
        {
            eActionType.ATTACK,
            eActionType.SLIP_DAMAGE,
            eActionType.ENCHANT_STRIKE_BACK,
            eActionType.ATTACK_FIELD,
            eActionType.UPPER_LIMIT_ATTACK,
            eActionType.DAMAGE_BY_ATTACK,
        };

    public static readonly List<eActionType> IGNORE_DAMAGE_CUT_ACTION = new List<eActionType>
    {
            eActionType.DESTROY,
            eActionType.FORCE_HP_CHANGE,
            eActionType.CONVERT_DAMAGE_OVER_TIME,
            eActionType.FOLLOW_UP_DAMAGE
    };

          public static readonly List<eActionType> CONVERT_DAMAGE_OVER_TIME_TARGET_ACTION = new List<eActionType>
          {
              eActionType.ATTACK,
              eActionType.ENCHANT_STRIKE_BACK,
              eActionType.ATTACK_FIELD,
              eActionType.UPPER_LIMIT_ATTACK,

          };
          public static readonly List<eActionType> IGNORE_RESET_DAMAGE_NUM_POS_ACTION = new List<eActionType>
          {
              eActionType.ATTACK_FIELD,
              eActionType.SLIP_DAMAGE,
              eActionType.CONVERT_DAMAGE_OVER_TIME
          };


        public static readonly Dictionary<eActionType, Func<List<float>, List<float>, bool, float>> SkillActionDictionary = new Dictionary<eActionType, Func<List<float>, List<float>, bool, float>>
    {
      {
        eActionType.ATTACK,
        calcAttackBaseParam
      },
      {
        eActionType.MOVE,
        getNoDisplay
      },
      {
        eActionType.KNOCK,
        getNoDisplay
      },
      {
        eActionType.HEAL,
        calcHealBaseParam
      },
      {
        eActionType.CURE,
        getNoDisplay
      },
      {
        eActionType.BARRIER,
        calcValueFirstBaseParam
      },
      {
        eActionType.REFLEXIVE,
        getNoDisplay
      },
      {
        eActionType.CHANGE_SPEED,
        calcSkillLevelParam
      },
      {
        eActionType.SLIP_DAMAGE,
        calcChargeParam
      },
      {
        eActionType.BUFF_DEBUFF,
        calcValueSecondParam2
      },
      {
        eActionType.CHARM,
        calcSkillLevelParam
      },
      {
        eActionType.BLIND,
        calcSkillLevelParam
      },
      {
        eActionType.SILENCE,
        calcSkillLevelParam
      },
      {
        eActionType.MODE_CHANGE,
        getNoDisplay
      },
      {
        eActionType.SUMMON,
        calcValueSecondParam
      },
      {
        eActionType.CHARGE_ENERGY,
        calcValueFirstBaseParam
      },
      {
        eActionType.TRIGER,
        getNoDisplay
      },
      {
        eActionType.DAMAGE_CHARGE,
        getNoDisplay
      },
      {
        eActionType.CHARGE,
        calcValueFirstBaseParam
      },
      {
        eActionType.DECOY,
        calcValueFirstBaseParam
      },
      {
        eActionType.NO_DAMAGE,
        calcValueFirstBaseParamNoCeil
      },
      {
        eActionType.CHANGE_PATTERN,
        getNoDisplay
      },
      {
        eActionType.IF_FOR_CHILDREN,
        getNoDisplay
      },
      {
        eActionType.REVIVAL,
        calcValueFirstBaseParam
      },
      {
        eActionType.CONTINUOUS_ATTACK,
        calcAttackBaseParam
      },
      {
        eActionType.GIVE_VALUE_AS_ADDITIVE,
        getNoDisplay
      },
      {
        eActionType.GIVE_VALUE_AS_MULTIPLE,
        getNoDisplay
      },
      {
        eActionType.IF_FOR_ALL,
        getNoDisplay
      },
      {
        eActionType.SEARCH_AREA_CHANGE,
        getNoDisplay
      },
      {
        eActionType.DESTROY,
        getNoDisplay
      },
      {
        eActionType.CONTINUOUS_ATTACK_NEARBY,
        getNoDisplay
      },
      {
        eActionType.ENCHANT_LIFE_STEAL,
        getNoDisplay
      },
      {
        eActionType.ENCHANT_STRIKE_BACK,
        calcValueFirstBaseParam
      },
      {
        eActionType.ACCUMULATIVE_DAMAGE,
        calcValueFirstBaseParam
      },
      {
        eActionType.SEAL,
        getNoDisplay
      },
      {
        eActionType.ATTACK_FIELD,
        calcAttackBaseParam
      },
      {
        eActionType.HEAL_FIELD,
        calcHealFieldBaseParam
      },
      {
        eActionType.CHANGE_PARAMETER_FIELD,
        calcValueFirstBaseParam2
      },
      {
        eActionType.ABNORMAL_STATE_FIELD,
        getNoDisplay
      },
      {
        eActionType.KETSUBAN,
        getNoDisplay
      },
      {
        eActionType.UB_CHANGE_TIME,
        getNoDisplay
      },
      {
        eActionType.LOOP_TRIGGER,
        getNoDisplay
      },
      {
        eActionType.IF_HAS_TARGET,
        getNoDisplay
      },
      {
        eActionType.WAVE_START_IDLE,
        getNoDisplay
      },
      {
        eActionType.SKILL_EXEC_COUNT,
        getNoDisplay
      },
      {
        eActionType.RATIO_DAMAGE,
        getNoDisplay
      },
      {
        eActionType.UPPER_LIMIT_ATTACK,
        getNoDisplay
      },
      {
        eActionType.REGENERATION,
        calcRegeneParam
      },
      {
        eActionType.BUFF_DEBUFF_CLEAR,
        getNoDisplay
      },
      {
        eActionType.LOOP_MOTION_BUFF_DEBUFF,
        calcValueSecondParam2
      },
      {
        eActionType.DIVISION,
        getNoDisplay
      },
      {
        eActionType.CHANGE_BODY_WIDTH,
        getNoDisplay
      },
      {
        eActionType.IF_EXISTS_FIELD_FOR_ALL,
        getNoDisplay
      },
      {
        eActionType.STEALTH,
        getNoDisplay
      },
      {
        eActionType.COUNT_BLIND,
        calcSkillLevelParam
      },
      {
        eActionType.MOVE_PARTS,
        getNoDisplay
      },
      {
        eActionType.COUNT_DOWN,
        getNoDisplay
      },
      {
        eActionType.STOP_FIELD,
        getNoDisplay
      },
      {
        eActionType.INHIBIT_HEAL,
        getNoDisplay
      },
      {
        eActionType.ATTACK_SEAL,
        getNoDisplay
      },
      {
        eActionType.FEAR,
        calcSkillLevelParam
      },
      {
        eActionType.AWE,
        getNoDisplay
      },
      {
        eActionType.TOAD,
        getNoDisplay
      },
      {
        eActionType.LOOP_MOTION_REPEAT,
        getNoDisplay
      },
      {
        eActionType.KNGHT_GUARD,
        calcKnightGuardParam
      },
      {
        eActionType.DAMAGE_CUT,
        calcValueFirstBaseParamRound
      },
      {
        eActionType.LOG_BARRIER,
        calcValueFirstBaseParamRound
      },
      {
        eActionType.GIVE_VALUE_AS_DIVIDE,
        getNoDisplay
      },
      {
        eActionType.ACTION_BY_HIT_COUNT,
        getNoDisplay
      },
      {
        eActionType.IGNORE_DECOY,
        getNoDisplay
      },
      {
        eActionType.PASSIVE,
        calcValueSecondParam
      },
      {
        eActionType.EVERY_ATTACK_CRITICAL,
        getNoDisplay
      }
    };
        public static readonly Dictionary<eActionType, Type> SkillActionTypeDictionary = new Dictionary<eActionType, Type>
        {
            {
                eActionType.ATTACK,
                typeof(AttackAction)
            },
            {
                eActionType.MOVE,
                typeof(MoveAction)
            },
            {
                eActionType.KNOCK,
                typeof(KnockAction)
            },
            {
                eActionType.HEAL,
                typeof(HealAction)
            },
            {
                eActionType.CURE,
                typeof(CureAction)
            },
            {
                eActionType.BARRIER,
                typeof(BarrierAction)
            },
            {
                eActionType.REFLEXIVE,
                typeof(ActionParameter)
            },
            {
                eActionType.CHANGE_SPEED,
                typeof(ChangeSpeedAction)
            },
            {
                eActionType.SLIP_DAMAGE,
                typeof(SlipDamageAction)
            },
            {
                eActionType.BUFF_DEBUFF,
                typeof(BuffDebuffAction)
            },
            {
                eActionType.CHARM,
                typeof(CharmAction)
            },
            {
                eActionType.BLIND,
                typeof(BlindAction)
            },
            {
                eActionType.SILENCE,
                typeof(SilenceAction)
            },
            {
                eActionType.MODE_CHANGE,
                typeof(ModeChangeAction)
            },
            {
                eActionType.SUMMON,
                typeof(SummonAction)
            },
            {
                eActionType.CHARGE_ENERGY,
                typeof(ChargeEnergyAction)
            },
            {
                eActionType.TRIGER,
                typeof(TriggerAction)
            },
            {
                eActionType.DAMAGE_CHARGE,
                typeof(DamageChargeAction)
            },
            {
                eActionType.CHARGE,
                typeof(ChargeAction)
            },
            {
                eActionType.DECOY,
                typeof(DecoyAction)
            },
            {
                eActionType.NO_DAMAGE,
                typeof(NoDamageAction)
            },
            {
                eActionType.CHANGE_PATTERN,
                typeof(ChangePatternAction)
            },
            {
                eActionType.IF_FOR_CHILDREN,
                typeof(IfForChildlenAction)
            },
            {
                eActionType.REVIVAL,
                typeof(RevivalAction)
            },
            {
                eActionType.CONTINUOUS_ATTACK,
                typeof(ContinuousAttackAction)
            },
            {
                eActionType.GIVE_VALUE_AS_ADDITIVE,
                typeof(GiveValueAdditiveAction)
            },
            {
                eActionType.GIVE_VALUE_AS_MULTIPLE,
                typeof(GiveValueMultipleAction)
            },
            {
                eActionType.IF_FOR_ALL,
                typeof(IfForAllAction)
            },
            {
                eActionType.SEARCH_AREA_CHANGE,
                typeof(SearchAreaChangeAction)
            },
            {
                eActionType.DESTROY,
                typeof(DestroyAction)
            },
            {
                eActionType.CONTINUOUS_ATTACK_NEARBY,
                typeof(ContinuousAttackNearByAction)
            },
            {
                eActionType.ENCHANT_LIFE_STEAL,
                typeof(EnchantLifeStealAction)
            },
            {
                eActionType.ENCHANT_STRIKE_BACK,
                typeof(EnchantStrikeBackAction)
            },
            {
                eActionType.ACCUMULATIVE_DAMAGE,
                typeof(AccumulativeDamageAction)
            },
            {
                eActionType.SEAL,
                typeof(SealAction)
            },
            {
                eActionType.ATTACK_FIELD,
                typeof(AttackFieldAction)
            },
            {
                eActionType.ABNORMAL_STATE_FIELD,
                typeof(AbnormalStateFieldAction)
            },
            {
                eActionType.HEAL_FIELD,
                typeof(HealFieldAction)
            },
            {
                eActionType.CHANGE_PARAMETER_FIELD,
                typeof(ChangeParameterFieldAction)
            },
            {
                eActionType.UB_CHANGE_TIME,
                typeof(UbChangeSpeedAction)
            },
            {
                eActionType.LOOP_TRIGGER,
                typeof(LoopTriggerAction)
            },
            {
                eActionType.IF_HAS_TARGET,
                typeof(IfHasTargetAction)
            },
            {
                eActionType.WAVE_START_IDLE,
                typeof(WaveStartIdleAction)
            },
            {
                eActionType.SKILL_EXEC_COUNT,
                typeof(SkillExecCountAction)
            },
            {
                eActionType.RATIO_DAMAGE,
                typeof(RatioDamageAction)
            },
            {
                eActionType.UPPER_LIMIT_ATTACK,
                typeof(UpperLimitAttackAction)
            },
            {
                eActionType.REGENERATION,
                typeof(RegenerationAction)
            },
            {
                eActionType.BUFF_DEBUFF_CLEAR,
                typeof(BuffDebuffClearAction)
            },
            {
                eActionType.LOOP_MOTION_BUFF_DEBUFF,
                typeof(LoopMotionBuffDebuffAction)
            },
            {
                eActionType.DIVISION,
                typeof(DivisionAction)
            },
            {
                eActionType.IF_EXISTS_FIELD_FOR_ALL,
                typeof(IfExistsFieldForAllAction)
            },
            {
                eActionType.STEALTH,
                typeof(StealthAction)
            },
            {
                eActionType.COUNT_DOWN,
                typeof(CountDownAction)
            },
            {
                eActionType.MOVE_PARTS,
                typeof(MovePartsAction)
            },
            {
                eActionType.COUNT_BLIND,
                typeof(CountBlindAction)
            },
            {
                eActionType.CHANGE_BODY_WIDTH,
                typeof(ChangeBodyWidthAction)
            },
            {
                eActionType.STOP_FIELD,
                typeof(StopFieldAction)
            },
            {
                eActionType.INHIBIT_HEAL,
                typeof(InhibitHealAction)
            },
            {
                eActionType.ATTACK_SEAL,
                typeof(AttackSealAction)
            },
            {
                eActionType.FEAR,
                typeof(FearAction)
            },
            {
                eActionType.AWE,
                typeof(AweAction)
            },
            {
                eActionType.TOAD,
                typeof(ToadAction)
            },
            {
                eActionType.LOOP_MOTION_REPEAT,
                typeof(LoopMotionRepeatAction)
            },
            {
                eActionType.FORCE_HP_CHANGE,
                typeof(ForceHpChangeAction)
            },
            {
                eActionType.KNGHT_GUARD,
                typeof(KnightGuardAction)
            },
            {
                eActionType.DAMAGE_CUT,
                typeof(DamageCutAction)
            },
            {
                eActionType.LOG_BARRIER,
                typeof(LogBarrierAction)
            },
            {
                eActionType.GIVE_VALUE_AS_DIVIDE,
                typeof(GiveValueDivideAction)
            },
            {
                eActionType.ACTION_BY_HIT_COUNT,
                typeof(ActionByHitCountAction)
            },
            {
                eActionType.HEAL_DOWN,
                typeof(HealDownAction)
            },
            {
                eActionType.PASSIVE_SEAL,
                typeof(PassiveSealAction)
            },
            {
                eActionType.PASSIVE_DAMAGE_UP,
                typeof(PassiveDamageUpAction)
            },
            {
                eActionType.DAMAGE_BY_ATTACK,
                typeof(DamageByBehaviourAction)
            },
            {
                eActionType.SPECIAL_IDLE,
                typeof(SpecialIdleAction)
            },
            {
                eActionType.CHANGE_RESIST_ID,
                typeof(ChangeResistIdAction)
            },
            {
                eActionType.DAMAGE_LIMIT,
                typeof(DamageLimitAction)
            },
            {
                eActionType.PASSIVE,
                typeof(ActionParameter)
            },
            {
                eActionType.CHANGE_ENERGY_RECOVERY_RATIO_BY_DAMAGE,
                typeof(ChangeEnergyRecoveryRatioByDamage)
            },
            {
                eActionType.IGNORE_DECOY,
                typeof(IgnoreDecoyAction)
            },
            {
                eActionType.CHANGE_SPEED_OVERLAP,
                typeof(ChangeSpeedOverlapAction)
            },
            {
                eActionType.EFFECT,
                typeof(EffectAction)
            },
            {
                eActionType.SPY,
                typeof(SpyAction)
            },
            {
                eActionType.EX_START_PASSIVE,
                typeof(ActionParameter)
            },
            {
                eActionType.EX_CONDITION_PASSIVE,
                typeof(ActionParameter)
            },
            {
                eActionType.CHARGE_ENERGY_FIELD,
                typeof(ChargeEnergyFieldAction)
            },
            {
                eActionType.CHARGE_ENERGY_BY_DAMAGE,
                typeof(ChargeEnergyByDamage)
            },
            {
                eActionType.ENERGY_DAMAGE_REDUCE,
                typeof(EnergyDamageReduceAction)
            },
            {
                eActionType.CHANGE_SPEED_OVERWRITE_FIELD,
                typeof(ChangeSpeedOverwriteFieldAction)
            },
            {
                eActionType.UNABLE_STATE_GUARD,
                typeof(UnableStateGuardAction)
            },
            {
                eActionType.UNABLE_STATE_GUARD_FOR_EXTRA_EFFECT,
                typeof(UnableStateGuardForExtraEffectAction)
            },
            {
                eActionType.COPY_ATK_PARAM,
                typeof(CopyAtkParamAction)
            },
            {
                eActionType.ACCUMULATIVE_DAMAGE_FOR_ALL_ENEMY,
                typeof(AccumulativeDamageActionForAllEnemy)
            },
            {
                eActionType.ATTACK_SEAL_FOR_ALL_ENEMY,
                typeof(AttackSealActionForAllEnemy)
            },
            {
                eActionType.EVERY_ATTACK_CRITICAL,
                typeof(EveryAttackCriticalAction)
            },
            {
                eActionType.ENVIRONMENT,
                typeof(EnvironmentAction)
            },
            {
                eActionType.PROTECT,
                typeof(ProtectAction)
            },
            {
                eActionType.CHANGE_CRITICAL_REFERENCE,
                typeof(ChangeCriticalReferenceAction)
            },
            {
                eActionType.IF_CONTAINS_UNIT_GROUP,
                typeof(IfContainsUnitGroupAction)
            },
            {
                eActionType.IF_CONTAINS_CHARA_TYPE_GROUP,
                typeof(IfContainsCharaTypeGroupAction)
            },
            {
                eActionType.LIMIT_ENERGY_RECOVER_RATE,
                typeof(LimitEnergyRecoveryRateAction)
            },
            {
                eActionType.SLIP_DAMAGE_UP,
                typeof(SlipDamageUpAction)
            },
            {
                eActionType.ALL_UNIT_SEAL_DAMAGE_CUT,
                typeof(AllUnitSealDamageCutAction)
            },
            {
                eActionType.SEAL_BUFF_DEBUFF,
                typeof(SealBuffDebuffAction)
            },
            {
                eActionType.ENCHANT_TRIGGER,
                typeof(EnchantTriggerAction)
            },
            {
                eActionType.TAUNT,
                typeof(TauntAction)
            },
            {
                eActionType.FORCE_CHANGE_SPEED,
                typeof(ForceChangeSpeedAction)
            },
            {
                eActionType.GUTS,
                typeof(GutsAction)
            },
            {
                eActionType.ABNORMAL_STATE_FORCE_HIT,
                typeof(AbnormalStateForceHitAction)
            },
            {
                eActionType.ENCHANT_PROTECT,
                typeof(EnchantProtectAction)
            },
            {
                eActionType.AUTO_REVIVAL,
                typeof(AutoRevivalAction)
            },
            {
                eActionType.HP_LOWER_LIMIT,
                typeof(HpLowerLimitAction)
            },
            {
                eActionType.DAMAGE_CUT_FOR_SPECIAL_NULLIFICATION,
                typeof(DamageCutForSpecialNullificationAction)
            },
            {
                eActionType.ETHEREALIZATION,
                typeof(EtherealizationAction)
            },
            {
                eActionType.TALENT_BONUS_ENHANCE_BUFF_DEBUFF,
                typeof(TalentBonusEnhanceBuffDebuffAction)
            },
            {
                eActionType.GIVE_VALUE_AS_LABYRINTH_ADDITIVE,
                typeof(GiveValueAdditiveForLabyrinthAction)
            },
            {
                eActionType.REDUCE_DAMAGE_BY_HIGHER_DEF,
                typeof(ReduceDamageHigherDefAction)
            },
            {
                eActionType.EXTEND_SLIP_DAMAGE,
                typeof(ExtendSlipDamageAction)
            },
            {
                eActionType.CONVERT_DAMAGE_OVER_TIME,
                typeof(ConvertDamageOverTimeAction)
            },
            {
                eActionType.ADD_ABNORMAL_EFFECT_TIME,
                typeof(AddAbnormalEffectTimeAction)
            },
            {
                eActionType.TRANSCEND_DAMAGE,
                typeof(TranscendDamageAction)
            },
            {
                eActionType.FOLLOW_UP_DAMAGE,
                typeof(FollowUpDamageAction)
            },
            {
                eActionType.CHANGE_SKILL_DAMAGE_RATE,
                typeof(ChangeSkillDamageRateAction)
            },
            {
                eActionType.ENCHANT_UB_TRIGGER_SEAL,
                typeof(EnchantUbTriggerSealAction)
            }
        };
        public static readonly Dictionary<eActionType, bool> ProtectEnableDic = new Dictionary<eActionType, bool>
        {
          { (eActionType)1, true },
          { (eActionType)2, false },
          { (eActionType)3, true },
          { (eActionType)4, false },
          { (eActionType)5, false },
          { (eActionType)6, false },
          { (eActionType)7, false },
          { (eActionType)8, true },
          { (eActionType)9, true },
          { (eActionType)10, true },
          { (eActionType)11, true },
          { (eActionType)12, true },
          { (eActionType)13, true },
          { (eActionType)14, false },
          { (eActionType)15, false },
          { (eActionType)16, true },
          { (eActionType)17, false },
          { (eActionType)18, false },
          { (eActionType)19, false },
          { (eActionType)20, false },
          { (eActionType)21, false },
          { (eActionType)22, false },
          { (eActionType)23, true },
          { (eActionType)24, false },
          { (eActionType)25, false },
          { (eActionType)26, false },
          { (eActionType)27, false },
          { (eActionType)28, true },
          { (eActionType)29, false },
          { (eActionType)30, false },
          { (eActionType)31, false },
          { (eActionType)32, false },
          { (eActionType)33, true },
          { (eActionType)34, true },
          { (eActionType)35, true },
          { (eActionType)36, false },
          { (eActionType)37, false },
          { (eActionType)38, false },
          { (eActionType)39, false },
          { (eActionType)41, false },
          { (eActionType)42, false },
          { (eActionType)43, false },
          { (eActionType)44, false },
          { (eActionType)45, false },
          { (eActionType)46, true },
          { (eActionType)47, true },
          { (eActionType)48, false },
          { (eActionType)49, true },
          { (eActionType)50, false },
          { (eActionType)51, false },
          { (eActionType)53, false },
          { (eActionType)54, false },
          { (eActionType)56, true },
          { (eActionType)57, true },
          { (eActionType)55, false },
          { (eActionType)58, false },
          { (eActionType)59, false },
          { (eActionType)52, false },
          { (eActionType)60, true },
          { (eActionType)90, false },
          { (eActionType)61, true },
          { (eActionType)62, true },
          { (eActionType)69, true },
          { (eActionType)70, true },
          { (eActionType)63, false },
          { (eActionType)71, false },
          { (eActionType)72, false },
          { (eActionType)73, false },
          { (eActionType)74, false },
          { (eActionType)75, false },
          { (eActionType)92, false },
          { (eActionType)93, false },
          { (eActionType)76, false },
          { (eActionType)80, false },
          { (eActionType)77, false },
          { (eActionType)78, false },
          { (eActionType)79, true },
          { (eActionType)81, false },
          { (eActionType)82, false },
          { (eActionType)83, false },
          { (eActionType)94, false },
          { (eActionType)95, false },
          { (eActionType)902, false },
          { (eActionType)901, false },
          { (eActionType)96, false },
          { (eActionType)97, false },
          { (eActionType)98, false },
          { (eActionType)99, false },
          { (eActionType)100, false },
          { (eActionType)101, true },
          { (eActionType)102, true },
          { (eActionType)103, false },
          { (eActionType)104, false },
          { (eActionType)105, false },
          { (eActionType)106, false },
          { (eActionType)107, false },
          { (eActionType)108, false },
          { (eActionType)109, false },
          { (eActionType)110, true },
          { (eActionType)111, false },
          { (eActionType)112, false },
          { (eActionType)113, false },
          { (eActionType)114, false },
          { (eActionType)115, true },
          { (eActionType)116, false },
          { (eActionType)117, false },
          { (eActionType)118, false },
          { (eActionType)119, false },
          { (eActionType)121, false },
          { (eActionType)122, false },
          { (eActionType)123, false },
          { (eActionType)124, false },
          { (eActionType)125, false },
          { (eActionType)126, false },
          { (eActionType)127, false },
          { (eActionType)128, false },
          { (eActionType)129, false },
          { (eActionType)130, false },
          { (eActionType)131, false },
          { (eActionType)132, false },
          { (eActionType)133, false },
          { (eActionType)134, false },
          { eActionType.CHANGE_SKILL_DAMAGE_RATE, false },
        };

        /*public static readonly Dictionary<int, eUbResponceVoiceType> UbResponceVoiceDictionary = new Dictionary<int, eUbResponceVoiceType>()
        {
          {
            1001,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2001,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1002,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2002,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1003,
            eUbResponceVoiceType.THANKS
          },
          {
            2003,
            eUbResponceVoiceType.THANKS
          },
          {
            1004,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2004,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1005,
            eUbResponceVoiceType.THANKS
          },
          {
            2005,
            eUbResponceVoiceType.THANKS
          },
          {
            1006,
            eUbResponceVoiceType.THANKS
          },
          {
            2006,
            eUbResponceVoiceType.THANKS
          },
          {
            1007,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2007,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1008,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2008,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1009,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2009,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1010,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2010,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1011,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2011,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1012,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2012,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1013,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2013,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1014,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2014,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1015,
            eUbResponceVoiceType.APPLOUD
          },
          {
            2015,
            eUbResponceVoiceType.APPLOUD
          },
          {
            1016,
            eUbResponceVoiceType.THANKS
          },
          {
            2016,
            eUbResponceVoiceType.THANKS
          },
          {
            1017,
            eUbResponceVoiceType.NONE
          },
          {
            2017,
            eUbResponceVoiceType.NONE
          }
        };*/

        private static float getNoDisplay(
      List<float> _parameters,
      List<float> _subParameters,
      bool _isLevelUp) => 0.0f;

        private static float calcSkillLevelParam(
          List<float> _parameters,
          List<float> _subParameters,
          bool _isLevelUp) => !_isLevelUp ? -1f : _parameters[0];

        private static float calcAttackBaseParam(
          List<float> _parameters,
          List<float> _subParameters,
          bool _isLevelUp)
        {
            float parameter1 = _parameters[0];
            double parameter2 = _parameters[1];
            float parameter3 = _parameters[2];
            float parameter4 = _parameters[3];
            float parameter5 = _parameters[4];
            float subParameter1 = _subParameters[0];
            float subParameter2 = _subParameters[1];
            float subParameter3 = _subParameters[2];
            double num = parameter3 * (double)parameter1;
            return Mathf.Floor((float)(parameter2 + num + (subParameter1 == 1.0 || subParameter1 == 3.0 ? subParameter2 : (double)subParameter3) * (parameter4 + parameter5 * (double)parameter1)));
        }

        private static float calcHealBaseParam(
          List<float> _parameters,
          List<float> _subParameters,
          bool _isLevelUp)
        {
            float parameter1 = _parameters[0];
            double parameter2 = _parameters[1];
            double parameter3 = _parameters[2];
            float parameter4 = _parameters[3];
            float parameter5 = _parameters[4];
            float parameter6 = _parameters[5];
            float subParameter1 = _subParameters[0];
            float subParameter2 = _subParameters[1];
            float subParameter3 = _subParameters[2];
            double num = parameter4 * (double)parameter1;
            return Mathf.Floor((float)(parameter3 + num + (subParameter1 == 1.0 ? subParameter2 : (double)subParameter3) * (parameter5 + parameter6 * (double)parameter1)));
        }

        private static float calcKnightGuardParam(
          List<float> _parameters,
          List<float> _subParameters,
          bool _isLevelUp)
        {
            float parameter1 = _parameters[0];
            double parameter2 = _parameters[1];
            float parameter3 = _parameters[2];
            float parameter4 = _parameters[3];
            float parameter5 = _parameters[4];
            float parameter6 = _parameters[5];
            double subParameter1 = _subParameters[0];
            float subParameter2 = _subParameters[1];
            float subParameter3 = _subParameters[2];
            float num = (int)parameter2 == 1 ? subParameter2 : subParameter3;
            return (int)(parameter3 + parameter4 * (double)parameter1 + (parameter5 + parameter6 * (double)parameter1) * num);
        }

        private static float calcHealFieldBaseParam(
          List<float> _parameters,
          List<float> _subParameters,
          bool _levelUp)
        {
            float parameter1 = _parameters[0];
            double parameter2 = _parameters[1];
            float parameter3 = _parameters[2];
            float parameter4 = _parameters[3];
            float parameter5 = _parameters[4];
            double parameter6 = _parameters[5];
            float subParameter1 = _subParameters[0];
            float subParameter2 = _subParameters[1];
            float subParameter3 = _subParameters[2];
            bool flag = subParameter1 == 2.0 || subParameter1 == 4.0;
            double num = parameter3 * (double)parameter1;
            return Mathf.Floor((float)(parameter2 + num + (flag ? subParameter3 : (double)subParameter2) * (parameter4 + parameter5 * (double)parameter1)));
        }

        private static float calcValueFirstBaseParam(
          List<float> _parameters,
          List<float> _subParameters,
          bool _levelUp)
        {
            float parameter = _parameters[0];
            return Mathf.Ceil(_parameters[1] + _parameters[2] * parameter);
        }

        private static float calcValueFirstBaseParam2(
          List<float> _parameters,
          List<float> _subParameters,
          bool _levelUp)
        {
            float parameter = _parameters[0];
            return BattleUtil.FloatToIntReverseTruncate(_parameters[1] + _parameters[2] * parameter);
        }

        private static float calcValueFirstBaseParamNoCeil(
          List<float> _parameters,
          List<float> _subParameters,
          bool _levelUp)
        {
            float parameter = _parameters[0];
            return _parameters[1] + _parameters[2] * parameter;
        }

        private static float calcValueFirstBaseParamRound(
          List<float> _parameters,
          List<float> _subParameters,
          bool _levelUp)
        {
            float parameter = _parameters[0];
            return Mathf.RoundToInt(_parameters[1] + _parameters[2] * parameter);
        }

        private static float calcValueSecondParam(
          List<float> _parameters,
          List<float> _subParameters,
          bool _isSkillLevelUp)
        {
            float parameter = _parameters[0];
            return Mathf.Ceil(_parameters[2] + _parameters[3] * parameter);
        }

        private static float calcValueSecondParam2(
          List<float> _parameters,
          List<float> _subParameters,
          bool _isSkillLevelUp)
        {
            float parameter = _parameters[0];
            return BattleUtil.FloatToIntReverseTruncate(_parameters[2] + _parameters[3] * parameter);
        }

        private static float calcChargeParam(
          List<float> _parameters,
          List<float> _subParameters,
          bool _isLevelUp)
        {
            float parameter = _parameters[0];
            return Mathf.Floor(_parameters[1] + _parameters[2] * parameter);
        }

        private static float calcRegeneParam(
          List<float> _parameters,
          List<float> _subParameters,
          bool _isLevelUp)
        {
            float parameter1 = _parameters[0];
            float parameter2 = _parameters[1];
            float parameter3 = _parameters[2];
            float parameter4 = _parameters[3];
            float parameter5 = _parameters[4];
            float subParameter1 = _subParameters[0];
            float subParameter2 = _subParameters[1];
            float subParameter3 = _subParameters[2];
            return _subParameters[3] != 1.0 ? 0.0f : Mathf.Floor((float)(parameter2 + parameter3 * (double)parameter1 + (parameter4 + parameter5 * (double)parameter1) * (subParameter1 == 1.0 ? subParameter2 : (double)subParameter3)));
        }

        public static eSkillEvolutionType CalcEvolutionSkillType(int _skillId)
        {
            var type = (eSkillEvolutionType)(_skillId / 10 % 10);
            return type == eSkillEvolutionType.EVOLUTION || type == eSkillEvolutionType.REVOLUTION
                ? type : eSkillEvolutionType.NORMAL;
        }

        public static bool IsEvolutionSkill(int _skillId) => _skillId / 10 % 10 == 1;

        public enum eBarrierType
        {
            PHYSIC_INVALID = 1,
            MAGIC_INVALID = 2,
            PHYSIC_ABSORB = 3,
            MAGIC_ABSORB = 4,
            PHYSIC_AND_MAGIC_INVALID = 5,
            PHYSIC_AND_MAGIC_ABSORB = 6,
        }
    }
}
