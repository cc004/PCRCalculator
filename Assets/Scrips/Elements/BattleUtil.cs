//using Elements.Data;

using System.Runtime.InteropServices;
using System.Collections.Generic;
using UnityEngine;

namespace Elements
{
  public class BattleUtil
  {
    internal const long MaxBattleParameter = BattleDefine.MAX_PARAMETER_VALUE;

    // IL2CPP uses CVTTSD2SI on x86 and FCVTZS on ARM64. Managed casts
    // alone change overflow and NaN results between runtimes.
    private static readonly Architecture Cpu = RuntimeInformation.ProcessArchitecture;

    internal static int TruncateToInt32(double value)
    {
        if (Cpu == Architecture.X64 || Cpu == Architecture.X86)
            return value >= int.MinValue && value < 2147483648d ? (int)value : int.MinValue;
        if (double.IsNaN(value)) return 0;
        if (double.IsPositiveInfinity(value) || value <= int.MinValue) return int.MinValue;
        return value >= int.MaxValue ? int.MaxValue : (int)value;
    }

    private static long TruncateToInt64(double value)
    {
        if (value >= long.MinValue && value < 9223372036854775808d) return (long)value;
        if (Cpu == Architecture.X64 || Cpu == Architecture.X86 || double.IsPositiveInfinity(value))
            return long.MinValue;
        if (double.IsNaN(value)) return 0;
        if (Cpu == Architecture.Arm)
        {
            // ARMv7 converts the magnitude to two unsigned words before negation.
            double magnitude = System.Math.Abs(value);
            long bits = unchecked((long)(magnitude >= 18446744073709551616d ? ulong.MaxValue : (ulong)magnitude));
            return value < 0d ? unchecked(-bits) : bits;
        }
        return value < 0d ? long.MinValue : long.MaxValue;
    }

    // The segment selector is truncated, while any negative value guarantees all hits.
    internal static bool GuaranteedCriticalSegment(double selector, int index) =>
        selector < 0d || (int)selector == index + 1;

    public static float GetCriticalRate(float critical, int level, int targetLevel)
        => critical * 0.05f * ((float)level / targetLevel) * 0.01f;

    internal static bool HasCriticalMultiplier(double multiplier)
        => !Approximately(multiplier, 0d);

    internal static bool IsCritical(float roll, float rate, bool overridden = false)
        => overridden ? roll == 0f
            : rate > 0f && !Approximately(rate, 0f) && LessThanOrApproximately(roll, rate);

    public static int CriticalRollCount(float rate)
    {
        if (!IsCritical(0f, rate))
            return 0;
        if (IsCritical(999 / 1000f, rate))
            return 1000;

        // BattleManager.Random returns the integer draw divided by 1000f.
        int start = 1, end = 999;
        while (start < end)
        {
            int roll = start + (end - start) / 2;
            if (IsCritical(roll / 1000f, rate))
                start = roll + 1;
            else
                end = roll;
        }
        return start;
    }

    internal static DoubleWithEx CriticalVariable(float rate, bool critical, bool overridden, int randomId)
#if DONT_USE_EX
        => critical ? 1.0 : 0.0;
#else
        => overridden ? (DoubleWithEx)(critical ? 1.0 : 0.0)
            : DoubleWithEx.BinomialThousandths(CriticalRollCount(rate), critical, randomId);
#endif

    public static float GetDodgeByLevelDiff(int level, BasePartsData _target)
    {
      float ret = 1.0f;
      if (!_target.Owner.IsBoss)
      {
        ret = 1f - Mathf.Max(_target.GetLevel() - level, 0f) / 100f;
      }
      return ret;
    }

    public static float CalcDodgeByLevelDiffUseParam(int _level, UnitCtrl _source, BasePartsData _target, bool _isExEquipSkillAction, float _coefficient = 1)
    {
      var owner = _target.Owner;

      if (owner.IsBoss)
          return 1f;

      int targetLevel = _target.GetLevel();
      float baseDodge = 1f + (float)(targetLevel - _level) / -100f;
      if (targetLevel - _level <= 0)
          baseDodge = 1f;
      baseDodge *= _coefficient;
      baseDodge = Mathf.Min(baseDodge, 1f);

      long targetResist = owner.AbnormalStateDodgeResistZero;
      long sourceHit = _source.AbnormalStateDodgeHitZero;

      if (!_source.IsBonusEnemy && !_source.IsBoss && !_isExEquipSkillAction)
          return baseDodge / (1f + targetResist / 10000f) * (1f + sourceHit / 10000f);

      return baseDodge;
    }


    /*public static bool IsCheckSupportChara(eBattleCategory _battleCategory)
    {
      switch (_battleCategory)
      {
        case eBattleCategory.QUEST:
        case eBattleCategory.TRAINING:
        case eBattleCategory.DUNGEON:
        case eBattleCategory.CLAN_BATTLE:
        case eBattleCategory.HATSUNE_BATTLE:
        case eBattleCategory.TOWER:
        case eBattleCategory.TOWER_EX:
        case eBattleCategory.TOWER_REHEARSAL:
        case eBattleCategory.GLOBAL_RAID:
        case eBattleCategory.TOWER_CLOISTER:
        case eBattleCategory.KAISER_BATTLE_MAIN:
        case eBattleCategory.KAISER_BATTLE_SUB:
        case eBattleCategory.SPACE_BATTLE:
          return true;
        default:
          return false;
      }
    }

    public static bool IsQuestSupportUnit(eBattleCategory _battleCategory, int _unitId)
    {
      EHPLBCOOOPK instance = Singleton<EHPLBCOOOPK>.Instance;
      switch (_battleCategory)
      {
        case eBattleCategory.QUEST:
        case eBattleCategory.TRAINING:
        case eBattleCategory.HATSUNE_BATTLE:
          if (instance.LBHMKBLOJOB != null && instance.LBHMKBLOJOB.ViewerId != 0 && instance.LBHMKBLOJOB.UnitId != 0)
            return _unitId == instance.LBHMKBLOJOB.UnitId;
          break;
      }
      return false;
    }*/

    public static bool Approximately(float _a, float _b) => Mathf.Abs(_b - _a) < Mathf.Max(1E-05f * Mathf.Max(Mathf.Abs(_a), Mathf.Abs(_b)), Mathf.Epsilon * 8f);

    public static bool Approximately(double _a, double _b) => System.Math.Abs(_b - _a) < System.Math.Max(1E-14 * System.Math.Max(System.Math.Abs(_a), System.Math.Abs(_b)), 2.220446049250313E-16);

    public static bool LessThanOrApproximately(float _lhs, float _rhs) => _lhs < _rhs || Approximately(_lhs, _rhs);

    public static bool LessThanOrApproximately(double _lhs, double _rhs) => _lhs < _rhs || Approximately(_lhs, _rhs);
    public static int FloatToInt(float _num)
    {
      if (_num >= 0.0)
      {
        int num = Mathf.CeilToInt(_num);
        return Approximately(_num, num) ? num : (int)_num;
      }
      int num1 = Mathf.FloorToInt(_num);
      return Approximately(_num, num1) ? num1 : (int)_num;
    }

    public static int DoubleToInt(double _num)
    {
      double rounded = _num >= 0d ? System.Math.Ceiling(_num) : System.Math.Floor(_num);
      int whole = TruncateToInt32(rounded);
      return Approximately(_num, whole) ? whole : TruncateToInt32(_num);
    }

    public static long DoubleToLong(double _num)
    {
      double rounded = _num >= 0d ? System.Math.Ceiling(_num) : System.Math.Floor(_num);
      long whole = TruncateToInt64(rounded);
      return Approximately(_num, whole) ? whole : TruncateToInt64(_num);
    }

    public static LongWithEx DoubleToLong(DoubleWithEx _num)
    {
      return _num.ToLongWithEx();
    }

    public static int FloatToIntReverseTruncate(float _num)
    {
      int num = (int)_num;
      if (Approximately(num, _num))
        return num;
      return _num <= 0.0 ? Mathf.FloorToInt(_num) : Mathf.CeilToInt(_num);
    }
    public static int DoubleToIntReverseTruncate(double _num)
    {
      int whole = TruncateToInt32(_num);
      if (Approximately(whole, _num)) return whole;
      return DoubleToInt(_num <= 0d ? System.Math.Floor(_num) : System.Math.Ceiling(_num));
    }

    public static long DoubleToLongReverseTruncate(double _num)
    {
      long whole = TruncateToInt64(_num);
      if (Approximately(whole, _num)) return whole;
      return DoubleToLong(_num <= 0d ? System.Math.Floor(_num) : System.Math.Ceiling(_num));
    }

    public static DoubleWithEx ReverseTruncateParameter(DoubleWithEx value)
    {
      return value.Select(x => DoubleToIntReverseTruncate(x), "ReverseInt");
    }

    public static LongWithEx DoubleToLongReverseTruncate(DoubleWithEx _num)
    {
#if DONT_USE_EX
      return DoubleToLongReverseTruncate((double)_num);
#else
      return _num.SelectLong(DoubleToLongReverseTruncate, "ReverseLong");
#endif
    }

    public static float FloatToPerMille(float _value)
    {
      return (float)FloatToInt(_value * 1000f) / 1000f;
    }

    internal static DoubleWithEx DamageEnergy(DoubleWithEx damage, double ratio)
    {
      // Zero-HP virtual enemies use Infinity in existing data. Keep the legacy
      // saturated gain finite so that a zero skill multiplier still gives zero.
      if (double.IsPositiveInfinity(ratio))
        return (double)damage > 0d ? int.MaxValue / 1000d : (double)damage < 0d ? int.MinValue / 1000d : 0d;
      return damage * ratio;
    }

    public static double CalcAttenuationForEnergy(double _start, double _additional)
    {
      var tiers = PCRCaculator.MainManager.Instance.databaseCache.tpRecoveryAttenuation;
      if (tiers == null || tiers.Length == 0 || tiers[0].limit_value != -1) return _additional;
      double used = _start, remaining = _additional, total = 0d;
      for (int i = 1; i < tiers.Length; i++)
      {
        var tier = tiers[i];
        if (tier.limit_value <= used) continue;
        if (used + remaining < tier.limit_value) return total + remaining * tier.correction_value;
        double portion = tier.limit_value - used;
        total += portion * tier.correction_value;
        remaining -= portion;
        used = tier.limit_value;
      }
      return total + remaining * tiers[0].correction_value;
    }

    public static long CalcAttenuationForLifeSteal(long _start, long _additional)
    {
      var tiers = PCRCaculator.MainManager.Instance.databaseCache.lifeStealAttenuation;
      if (tiers == null || tiers.Length == 0 || tiers[0].limit_value != -1) return _additional;
      double total = 0d;
      double rate = tiers[0].correction_value;
      for (int i = 1; i < tiers.Length; i++)
      {
        var tier = tiers[i];
        if (tier.limit_value <= _start) continue;
        long available = tier.limit_value - _start;
        if (_additional <= available)
        {
          rate = tier.correction_value;
          break;
        }
        total += available * tier.correction_value;
        _additional -= available;
        _start = tier.limit_value;
      }
      return DoubleToLongReverseTruncate(total + _additional * rate);
    }

#if !DONT_USE_EX
    // Preserve expressions when a random outcome has not been resolved yet.
    internal static DoubleWithEx CalcAttenuationForEnergy(DoubleWithEx _start, DoubleWithEx _additional) =>
        _start.IsConstant && _additional.IsConstant
            ? CalcAttenuationForEnergy((double)_start, (double)_additional)
            : AttenuateExpression(PCRCaculator.MainManager.Instance.databaseCache.tpRecoveryAttenuation, _start, _additional);

    internal static LongWithEx CalcAttenuationForLifeSteal(LongWithEx _start, LongWithEx _additional)
    {
      var start = (DoubleWithEx)_start;
      var additional = (DoubleWithEx)_additional;
      if (start.IsConstant && additional.IsConstant)
        return CalcAttenuationForLifeSteal((long)_start, (long)_additional);
      return DoubleToLongReverseTruncate(AttenuateExpression(
          PCRCaculator.MainManager.Instance.databaseCache.lifeStealAttenuation, start, additional));
    }

    private static DoubleWithEx AttenuateExpression(PCRCaculator.SQL.RecoveryAttenuation[] tiers,
        DoubleWithEx previous, DoubleWithEx amount)
    {
      if (tiers == null || tiers.Length == 0 || tiers[0].limit_value != -1) return amount;
      DoubleWithEx result = 0d;
      for (int i = 1; i < tiers.Length; i++)
      {
        double limit = tiers[i].limit_value;
        var portion = (previous + amount).Min(limit) - previous.Min(limit);
        result += portion * tiers[i].correction_value;
        previous += portion;
        amount -= portion;
      }
      return result + amount * tiers[0].correction_value;
    }
#endif

    internal static double ClampEnergy(double value, double maximum) =>
        DoubleToPerMile(System.Math.Max(0d, System.Math.Min(value, maximum)));

    public static double DoubleToPerMile(double _value)
    {
      return DoubleToLong(_value * BattleDefine.TRANCATION_DIGIT) / (double)BattleDefine.TRANCATION_DIGIT;
    }
    public static FloatWithEx FloatToIntReverseTruncate(FloatWithEx _num)
    {
      return _num.Select(x => FloatToIntReverseTruncate(x), "ceil");
    }
    public static FloatWithEx FloatToInt(FloatWithEx _num)
    {
      return _num.Select(x => FloatToInt(x), "floor");
    }
    public static eUnitRespawnPos SearchRespawnPos(
      eUnitRespawnPos _basePos,
      List<UnitCtrl> _unitList)
    {
      if (_unitList.FindIndex(e => e.RespawnPos == _basePos) == -1)
        return _basePos;
      int basePos = (int)_basePos;
      int index1 = 0;
      bool flag1 = _basePos == eUnitRespawnPos.MAIN_POS_1;
      int index2 = 0;
      bool flag2 = _basePos == eUnitRespawnPos.SUB_POS_5;
      for (index1 = 1; index1 <= basePos && _unitList.FindIndex(e => e.RespawnPos == (eUnitRespawnPos)(basePos - index1)) != -1; index1++)
      {
        if (index1 == basePos)
          flag1 = true;
      }
      for (index2 = 1; index2 <= 9 - basePos && _unitList.FindIndex(e => e.RespawnPos == (eUnitRespawnPos)(basePos + index2)) != -1; index2++)
      {
        if (index2 == 9 - basePos)
          flag2 = true;
      }
      if (!flag2 && !flag1)
        return index2 < index1 ? (eUnitRespawnPos)(basePos + index2) : (eUnitRespawnPos)(basePos - index1);
      if (flag2 && !flag1)
        return (eUnitRespawnPos)(basePos - index1);
      return flag1 && !flag2 ? (eUnitRespawnPos)(basePos + index2) : _basePos;
    }

    public static void SortPosition(
      List<UnitCtrl> _unitList,
      float[] _searchAreaList,
      int[] _posList,
      bool _isWithId)
    {
      int num1 = _unitList.Count - 1;
      for (int index1 = 0; index1 < num1; ++index1)
      {
        for (int index2 = num1; index2 > index1; --index2)
        {
          float searchArea1 = _searchAreaList[index2 - 1];
          float searchArea2 = _searchAreaList[index2];
          int num2 = searchArea1 > (double)searchArea2 ? 1 : 0;
          bool flag = false;
          if (_isWithId)
            flag = searchArea1 == (double)searchArea2 && _unitList[_posList[index2 - 1]].UnitId > _unitList[_posList[index2]].UnitId;
          int num3 = flag ? 1 : 0;
          if ((num2 | num3) != 0)
          {
            int pos = _posList[index2];
            _posList[index2] = _posList[index2 - 1];
            _posList[index2 - 1] = pos;
            float searchArea3 = _searchAreaList[index2];
            _searchAreaList[index2] = _searchAreaList[index2 - 1];
            _searchAreaList[index2 - 1] = searchArea3;
          }
        }
      }
    }

    /*public static void CreateVeryHardBackgroundEffect()
    {
      if (!QuestDefine.IsVeryHardQuest(Singleton<EHPLBCOOOPK>.Instance.OIPDBCEJAPK))
        return;
      ResourceManager instance = ManagerSingleton<ResourceManager>.Instance;
      instance.AddLoadBundleId(eBundleId.BATTLE_VERY_HARD_FX_BG);
      instance.AddLoadResourceId(eResourceId.FX_BATTLE_VERY_HARD_BG);
      instance.AddInstantiateGameObject(eResourceId.FX_BATTLE_VERY_HARD_BG, ExceptNGUIRoot.Transform);
    }*/
  }
}
