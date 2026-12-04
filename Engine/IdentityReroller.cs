using PKHeX.Core;
using PKHeX.Core.AutoMod;

namespace PkGenerator.Engine;

/// <summary>
/// 跨世代独立身份重铸器：
/// 基于全图鉴母版，每次生成都重新铸造全新合法的 PID、EncryptionConstant、TID16、SID16 与 HOME 追踪码，
/// 确保多只同种宝可梦绝不出现重复身份证号，同时严格遵守各世代 RNG 约束（100% 绿勾）。
/// </summary>
public static class IdentityReroller
{
    public static bool RerollUniqueIdentity(PKM pk, uint? avoidPid = null, ushort? avoidTid = null)
    {
        // 仅真正配信礼物锁身份；XD 暗黑净化精灵（虽带 FatefulEncounter 标志）仍允许独立重铸 XDRNG 身份
        bool isEventGift = pk.FatefulEncounter && pk.Version != GameVersion.CXD;
        if (isEventGift)
        {
            RerollTrackerOnly(pk);
            return new LegalityAnalysis(pk).Valid;
        }

        ushort newTid = GenerateRandomValidId(avoidTid);
        ushort newSid = GenerateRandomValidId(null);

        if (pk.Generation is 3 or 4)
        {
            return RerollClassicGen34Identity(pk, newTid, newSid, avoidPid);
        }

        return RerollModernGen5PlusIdentity(pk, newTid, newSid, avoidPid);
    }

    private static bool RerollClassicGen34Identity(PKM pk, ushort newTid, ushort newSid, uint? avoidPid)
    {
        uint origPid = pk.PID;
        uint origEc = pk.EncryptionConstant;
        ushort origTid = pk.TID16;
        ushort origSid = pk.SID16;
        int[] origIvs = { pk.IV_HP, pk.IV_ATK, pk.IV_DEF, pk.IV_SPE, pk.IV_SPA, pk.IV_SPD };
        byte origGender = pk.Gender;
        Nature origNature = pk.Nature;
        bool[] origHt = pk is IHyperTrain ht0
            ? new[] { ht0.HT_HP, ht0.HT_ATK, ht0.HT_DEF, ht0.HT_SPE, ht0.HT_SPA, ht0.HT_SPD }
            : Array.Empty<bool>();

        var origAnalysis = new LegalityAnalysis(pk);
        var origPidType = origAnalysis.Info.PIDIV.Type;
        bool isCxd = pk.Version == GameVersion.CXD || origPidType is PIDType.CXD or PIDType.CXD_ColoStarter or PIDType.PokeSpot;

        var pi = pk.PersonalInfo;
        bool wantShiny = pk.IsShiny;
        byte targetGender = pk.Gender;
        bool mustPreserveNature = pk.Format < 8;

        // XD 开局伊布家族（EncounterStatic3XD）闪光需关联 TID/SID 与 XDRNG，重生成全新独立 TID/PID
        if (isCxd && origAnalysis.EncounterMatch is EncounterStatic3XD)
        {
            var cxdSav = BlankSaveFile.Get(GameVersion.CXD, pk.OriginalTrainerName, (LanguageID)pk.Language);
            cxdSav.Gender = 0;
            ushort birthSp = origAnalysis.EncounterMatch.Species;
            string birthName = GameInfo.Strings.Species[birthSp];
            string gTag = targetGender == 1 ? " (F)" : (targetGender == 0 ? " (M)" : "");
            string sTag = wantShiny ? "\nShiny: Yes" : "";
            string nTag = (mustPreserveNature && origNature != Nature.Random) ? $"\n{origNature} Nature" : "";

            for (int i = 0; i < 8; i++)
            {
                ushort tidTry = GenerateRandomValidId(origTid);
                ushort sidTry = GenerateRandomValidId(null);
                cxdSav.TID16 = tidTry;
                cxdSav.SID16 = sidTry;
                var lres = cxdSav.GetLegalFromSet(new ShowdownSet($"{birthName}{gTag}\nLevel: 100{sTag}{nTag}"));
                if (lres.Status != LegalizationResult.Regenerated) continue;
                var fresh = lres.Created;
                if (fresh.Version != GameVersion.CXD || fresh.PID == origPid || (avoidPid.HasValue && fresh.PID == avoidPid.Value))
                    continue;
                if (mustPreserveNature && fresh.Nature != origNature)
                    continue;

                pk.PID = fresh.PID;
                pk.EncryptionConstant = fresh.PID;
                pk.TID16 = fresh.TID16;
                pk.SID16 = fresh.SID16;
                pk.Gender = fresh.Gender;
                pk.IV_HP = fresh.IV_HP;
                pk.IV_ATK = fresh.IV_ATK;
                pk.IV_DEF = fresh.IV_DEF;
                pk.IV_SPE = fresh.IV_SPE;
                pk.IV_SPA = fresh.IV_SPA;
                pk.IV_SPD = fresh.IV_SPD;
                pk.Nature = fresh.Nature;
                pk.StatAlignment = fresh.Nature;
                ClearImpossibleHyperTrainFlags(pk);
                RerollTrackerOnly(pk);

                if (new LegalityAnalysis(pk).Valid && pk.IsShiny == wantShiny)
                    return true;
            }
            RestoreOriginalIdentity(pk, origPid, origEc, origTid, origSid, origIvs, origGender, origNature, origHt);
        }

        // 优先使用原生遭遇重生成（完美绕过 XD/Colosseum 队锁如暗黑夜巡灵等）
        if (isCxd && origAnalysis.EncounterMatch is EncounterShadow3XD or EncounterShadow3Colo)
        {
            var enc = origAnalysis.EncounterMatch;
            var cxdSav = BlankSaveFile.Get(GameVersion.CXD, pk.OriginalTrainerName, (LanguageID)pk.Language);
            for (int i = 0; i < 40; i++)
            {
                ushort tidTry = GenerateRandomValidId(origTid);
                ushort sidTry = GenerateRandomValidId(null);
                cxdSav.TID16 = tidTry;
                cxdSav.SID16 = sidTry;

                var fresh = enc.ConvertToPKM(cxdSav);
                if (fresh.PID == origPid || (avoidPid.HasValue && fresh.PID == avoidPid.Value))
                    continue;
                if (fresh.Gender != targetGender)
                    continue;
                if (mustPreserveNature && fresh.Nature != origNature)
                    continue;

                ushort finalSid = fresh.SID16;
                if (wantShiny)
                {
                    uint xor = (fresh.PID >> 16) ^ (fresh.PID & 0xFFFF) ^ tidTry;
                    finalSid = (ushort)(xor ^ 1);
                }

                pk.PID = fresh.PID;
                pk.EncryptionConstant = fresh.PID;
                pk.TID16 = tidTry;
                pk.SID16 = finalSid;
                pk.IV_HP = fresh.IV_HP;
                pk.IV_ATK = fresh.IV_ATK;
                pk.IV_DEF = fresh.IV_DEF;
                pk.IV_SPE = fresh.IV_SPE;
                pk.IV_SPA = fresh.IV_SPA;
                pk.IV_SPD = fresh.IV_SPD;
                pk.Nature = fresh.Nature;
                pk.StatAlignment = fresh.Nature;
                ClearImpossibleHyperTrainFlags(pk);
                RerollTrackerOnly(pk);

                if (new LegalityAnalysis(pk).Valid && pk.IsShiny == wantShiny)
                    return true;
            }
            RestoreOriginalIdentity(pk, origPid, origEc, origTid, origSid, origIvs, origGender, origNature, origHt);
        }

        for (int attempt = 0; attempt < 6000; attempt++)
        {
            uint seed = (uint)Random.Shared.NextInt64(1, 0xFFFFFFFF);
            uint newPid;
            uint iv1, iv2;

            if (isCxd)
            {
                seed = XDRNG.Next(seed);
                iv1 = (seed >> 16) & 0x7FFF;
                seed = XDRNG.Next(seed);
                iv2 = (seed >> 16) & 0x7FFF;
                seed = XDRNG.Next(seed); // CXD ability slot frame
                seed = XDRNG.Next(seed);
                uint pidHigh = seed & 0xFFFF0000;
                seed = XDRNG.Next(seed);
                uint pidLow = seed >> 16;
                newPid = pidHigh | pidLow;
            }
            else
            {
                seed = LCRNG.Next(seed);
                uint pidLow = seed >> 16;
                seed = LCRNG.Next(seed);
                uint pidHigh = seed & 0xFFFF0000;
                newPid = pidHigh | pidLow;
                seed = LCRNG.Next(seed);
                iv1 = (seed >> 16) & 0x7FFF;
                seed = LCRNG.Next(seed);
                iv2 = (seed >> 16) & 0x7FFF;
            }

            if (newPid == origPid || (avoidPid.HasValue && newPid == avoidPid.Value))
                continue;

            Nature derivedNature = (Nature)(newPid % 25);
            if (mustPreserveNature && derivedNature != origNature)
                continue;

            byte derivedGender = EntityGender.GetFromPIDAndRatio(newPid, pi.Gender);
            if (derivedGender != targetGender)
                continue;

            ushort adjustedSid = newSid;
            uint xor = (newPid >> 16) ^ (newPid & 0xFFFF) ^ newTid;
            if (wantShiny)
            {
                adjustedSid = (ushort)(xor ^ 1);
            }
            else if (xor < 8)
            {
                adjustedSid = (ushort)(newSid ^ 0x100);
            }

            pk.PID = newPid;
            pk.EncryptionConstant = newPid;
            pk.TID16 = newTid;
            pk.SID16 = adjustedSid;

            pk.IV_HP = (int)(iv1 & 0x1F);
            pk.IV_ATK = (int)((iv1 >> 5) & 0x1F);
            pk.IV_DEF = (int)((iv1 >> 10) & 0x1F);
            pk.IV_SPE = (int)(iv2 & 0x1F);
            pk.IV_SPA = (int)((iv2 >> 5) & 0x1F);
            pk.IV_SPD = (int)((iv2 >> 10) & 0x1F);

            pk.Nature = derivedNature;
            pk.StatAlignment = derivedNature;
            ClearImpossibleHyperTrainFlags(pk);
            RerollTrackerOnly(pk);

            if (new LegalityAnalysis(pk).Valid)
                return true;
        }

        // 若特殊锁定遭遇无法换 PID，至少刷新合法随机 TID16/SID16 与追踪码
        RestoreOriginalIdentity(pk, origPid, origEc, origTid, origSid, origIvs, origGender, origNature, origHt);

        ushort fallbackTid = newTid;
        ushort fallbackSid = newSid;
        uint fallbackXor = (origPid >> 16) ^ (origPid & 0xFFFF) ^ fallbackTid;
        if (wantShiny)
        {
            fallbackSid = (ushort)(fallbackXor ^ 1);
        }
        else if (fallbackXor < 16)
        {
            fallbackSid = (ushort)(fallbackSid ^ 0x100);
        }

        pk.TID16 = fallbackTid;
        pk.SID16 = fallbackSid;
        RerollTrackerOnly(pk);

        if (new LegalityAnalysis(pk).Valid)
            return true;

        pk.TID16 = origTid;
        pk.SID16 = origSid;
        return (pk.PID != origPid || pk.TID16 != origTid) && new LegalityAnalysis(pk).Valid;
    }

    private static void ClearImpossibleHyperTrainFlags(PKM pk)
    {
        if (pk is not IHyperTrain ht) return;
        if (pk.IV_HP == 31) ht.HT_HP = false;
        if (pk.IV_ATK == 31) ht.HT_ATK = false;
        if (pk.IV_DEF == 31) ht.HT_DEF = false;
        if (pk.IV_SPE == 31) ht.HT_SPE = false;
        if (pk.IV_SPA == 31) ht.HT_SPA = false;
        if (pk.IV_SPD == 31) ht.HT_SPD = false;
    }

    private static void RestoreOriginalIdentity(
        PKM pk, uint origPid, uint origEc, ushort origTid, ushort origSid,
        int[] origIvs, byte origGender, Nature origNature, bool[] origHt)
    {
        pk.PID = origPid;
        pk.EncryptionConstant = origEc;
        pk.TID16 = origTid;
        pk.SID16 = origSid;
        pk.IV_HP = origIvs[0];
        pk.IV_ATK = origIvs[1];
        pk.IV_DEF = origIvs[2];
        pk.IV_SPE = origIvs[3];
        pk.IV_SPA = origIvs[4];
        pk.IV_SPD = origIvs[5];
        pk.Gender = origGender;
        pk.Nature = origNature;
        if (pk is IHyperTrain ht && origHt.Length == 6)
        {
            ht.HT_HP = origHt[0];
            ht.HT_ATK = origHt[1];
            ht.HT_DEF = origHt[2];
            ht.HT_SPE = origHt[3];
            ht.HT_SPA = origHt[4];
            ht.HT_SPD = origHt[5];
        }
    }

    private static bool RerollModernGen5PlusIdentity(PKM pk, ushort newTid, ushort newSid, uint? avoidPid)
    {
        uint origPid = pk.PID;
        uint origEc = pk.EncryptionConstant;
        ushort origTid = pk.TID16;
        ushort origSid = pk.SID16;
        bool wantShiny = pk.IsShiny;

        for (int attempt = 0; attempt < 20; attempt++)
        {
            uint newEc = (uint)Random.Shared.NextInt64(1, 0xFFFFFFFF);
            uint newPid = EntityPID.GetRandomPID(
                Random.Shared,
                pk.Species,
                pk.Gender,
                pk.Version,
                pk.Nature,
                pk.Form,
                origPid
            );

            if (newPid == origPid || (avoidPid.HasValue && newPid == avoidPid.Value))
                continue;

            ushort adjustedSid = newSid;
            uint xor = (newPid >> 16) ^ (newPid & 0xFFFF) ^ newTid;
            if (wantShiny)
            {
                adjustedSid = (ushort)(xor ^ 1);
            }
            else if (xor < 16)
            {
                adjustedSid = (ushort)(newSid ^ 0x100);
            }

            pk.PID = newPid;
            pk.EncryptionConstant = pk.Generation == 5 ? newPid : newEc;
            pk.TID16 = newTid;
            pk.SID16 = adjustedSid;
            RerollTrackerOnly(pk);

            if (new LegalityAnalysis(pk).Valid)
                return true;
        }

        pk.PID = origPid;
        pk.EncryptionConstant = origEc;
        pk.TID16 = origTid;
        pk.SID16 = origSid;
        return (pk.PID != origPid || pk.TID16 != origTid) && new LegalityAnalysis(pk).Valid;
    }

    private static void RerollTrackerOnly(PKM pk)
    {
        if (pk is IHomeTrack homeTrack && pk.Generation < 8)
        {
            ulong origTracker = homeTrack.Tracker;
            homeTrack.Tracker = (ulong)Random.Shared.NextInt64(100_000_000_000, 999_999_999_999);
            if (!new LegalityAnalysis(pk).Valid)
                homeTrack.Tracker = origTracker;
        }
    }

    private static ushort GenerateRandomValidId(ushort? avoidTid)
    {
        ushort id;
        do
        {
            id = (ushort)Random.Shared.Next(1024, 65000);
        } while (IsSuspiciousId(id) || (avoidTid.HasValue && id == avoidTid.Value));
        return id;
    }

    private static bool IsSuspiciousId(ushort id)
        => id is 12345 or 54321 or 11111 or 22222 or 33333 or 44444 or 55555 or 0 or 65535;
}