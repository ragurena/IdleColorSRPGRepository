using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
//using OpenCvSharp;

public class ModelProduction : MonoBehaviour
{

    public enum TypeUpgrade { INCREASE = 1, MAX = 2 };

    // Start is called before the first frame update
    //int a = 0;
    void Start()
    {
        //Debug.Log("a : " + a);
        //a++;
    }

    // Update is called once per frame
    void Update()
    {

    }

    //RGB値を生産する
    public bool Increase(ref ulong Target, ulong IncreaseValue, ulong MaxValue)
    {
        //Debug.Log("Increaseが呼ばれた");
        bool result = false;

        if (Target + IncreaseValue <= MaxValue)
        {
            Target += IncreaseValue;
            result = true;
        }
        else
        {
            Target = MaxValue;
            result = false;
        }

        return result;
    }

    //クリック増加量を強化する
    public bool UpgradeValue(ref ulong SourceValue, ref ulong Cost, ref ulong UpgradeValue, TypeUpgrade TypeUpgrade)
    {
        Debug.Log("UpUpgradeValueが呼ばれた");
        bool result = false;

        if(SourceValue >= Cost)
        {
            SourceValue -= Cost;
            if (TypeUpgrade == TypeUpgrade.INCREASE)
            {
                UpgradeValue += 1 + (ulong)(UpgradeValue * 0.5);
                Cost = NextIncreaseCost(UpgradeValue);
            }
            else if (TypeUpgrade == TypeUpgrade.MAX)
            {
                UpgradeValue = (ulong)(UpgradeValue * 2);
                Cost = NextMaxCost(UpgradeValue);
            }

            result = true;
        }

        return result;
    }

    // 基礎の増加量だけを見て次の＋UPコストを出す。ブーストは見ない。
    public static ulong NextIncreaseCost(ulong baseIncrease)
    {
        if (baseIncrease < 1)
            baseIncrease = 1;
        ulong value = 1;
        ulong cost = 16;
        int guard = 0;
        while (value < baseIncrease && guard++ < 100000)
        {
            ulong step = 1UL + (ulong)(value * 0.5);
            ulong next = value + step;
            if (next <= value)
                return cost < 1 ? 1UL : cost;
            if (next >= baseIncrease)
            {
                value = baseIncrease;
                ulong raised = (ulong)(cost * (1.0 + value * 0.025));
                return raised < 1 ? 1UL : raised;
            }
            value = next;
            ulong raisedOnLadder = (ulong)(cost * (1.0 + value * 0.025));
            cost = raisedOnLadder < 1 ? 1UL : raisedOnLadder;
        }
        return cost < 1 ? 1UL : cost;
    }

    public static ulong NextMaxCost(ulong maxValue)
    {
        if (maxValue < 1024)
            maxValue = 1024;
        ulong max = 1024;
        ulong cost = 512;
        int guard = 0;
        while (max < maxValue && guard++ < 10000)
        {
            if (max > ulong.MaxValue / 2)
            {
                max = maxValue;
                break;
            }
            max *= 2;
            if (cost > ulong.MaxValue / 2)
                cost = ulong.MaxValue;
            else
                cost *= 2;
            if (cost > max)
                cost = max;
        }
        if (max != maxValue)
        {
            cost = maxValue / 2;
            if (cost < 1)
                cost = 1;
        }
        return cost < 1 ? 1UL : cost;
    }

}
