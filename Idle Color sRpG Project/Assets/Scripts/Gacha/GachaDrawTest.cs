#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

// 固定シードで排出を数える。Console に出すだけ。本番処理には入らない。
public static class GachaDrawTest
{
    public static void LogSample(int pulls, int seed)
    {
        Dictionary<string, int> counts = GachaOdds.CountKinds(pulls, seed, new StillState());
        Debug.Log("[GachaDrawTest] pulls=" + pulls.ToString() + " seed=" + seed.ToString());
        foreach (KeyValuePair<string, int> pair in counts)
            Debug.Log("[GachaDrawTest] " + pair.Key + " = " + pair.Value.ToString());
    }

    public static void LogPityCrossing()
    {
        GachaState state = new GachaState();
        state.PityCount = 20;
        int gained = state.NoteDraws(10);
        Debug.Log("[GachaDrawTest] pity from 20 +10 draws -> tickets=" + gained.ToString()
            + " pityLeft=" + state.PityCount.ToString()
            + " select=" + state.SelectTickets.ToString());
    }

    public static void LogTicketOrder()
    {
        GachaState state = new GachaState();
        state.FreeTickets = 3;
        state.PaidTickets = 5;
        int usedFree;
        int usedPaid;
        bool ok = state.TryConsumeTickets(4, out usedFree, out usedPaid);
        Debug.Log("[GachaDrawTest] consume4 free3+paid5 ok=" + ok.ToString()
            + " usedFree=" + usedFree.ToString()
            + " usedPaid=" + usedPaid.ToString()
            + " freeLeft=" + state.FreeTickets.ToString()
            + " paidLeft=" + state.PaidTickets.ToString());
    }
}
#endif
