using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>군단과 포섭 인원의 공통 집계. 등록된 대상만 한 번씩 셉니다.</summary>
public static class GamePopulation
{
    private static readonly HashSet<int> Minions = new HashSet<int>();
    private static readonly HashSet<int> Humans = new HashSet<int>();

    public static int MinionCount => Minions.Count;
    public static int BribedHumanCount => Humans.Count;

    public static void AddMinion(int id)
    {
        if (Minions.Add(id)) GameStateEvents.RaiseMinionCountChanged(Minions.Count);
    }

    public static void RemoveMinion(int id)
    {
        if (Minions.Remove(id)) GameStateEvents.RaiseMinionCountChanged(Minions.Count);
    }

    public static void AddHuman(int id)
    {
        if (Humans.Add(id)) GameStateEvents.RaiseBribedHumanCountChanged(Humans.Count);
    }

    public static void RemoveHuman(int id)
    {
        if (Humans.Remove(id)) GameStateEvents.RaiseBribedHumanCountChanged(Humans.Count);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Minions.Clear();
        Humans.Clear();
    }
}
