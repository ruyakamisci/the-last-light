using UnityEngine;
using System;

public abstract class PuzzleBase : MonoBehaviour
{
    public abstract void OpenPuzzle(Action<bool> callback);
}