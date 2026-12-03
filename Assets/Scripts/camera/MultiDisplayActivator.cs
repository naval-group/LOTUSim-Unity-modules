/*
 * Copyright (c) 2025 Naval Group
 *
 * This program and the accompanying materials are made available under the
 * terms of the Eclipse Public License 2.0 which is available at
 * https://www.eclipse.org/legal/epl-2.0.
 *
 * SPDX-License-Identifier: EPL-2.0
 */

// --------------------------------------------------------------------------------------------------------------------
//  MultiDisplayActivator.cs
//
//  Description:
//  In a built player, Unity only drives Display 1 unless extra displays are activated from code.
//  This activates Display 1..DisplayCount (default 1-3) once at startup, so cameras whose
//  Target Display is 2 or 3 render on the extra monitors. No scene setup needed.
//  Has no effect in the Editor (use the Game view's Display dropdown there).
// --------------------------------------------------------------------------------------------------------------------

using UnityEngine;

public static class MultiDisplayActivator
{
    /// <summary>Number of displays to drive, counting Display 1. 3 = Displays 1, 2 and 3.</summary>
    private const int DisplayCount = 3;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ActivateDisplays()
    {
        // The Editor always reports a single display; multi-display is previewed via the Game view dropdown.
        if (Application.isEditor)
            return;

        int available = Display.displays.Length;
        int count = Mathf.Min(DisplayCount, available);

        // Display 1 (index 0) is always active; activate the rest.
        for (int i = 1; i < count; i++)
            Display.displays[i].Activate();

        if (available < DisplayCount)
            Debug.LogWarning($"[MultiDisplayActivator] {DisplayCount} displays requested, only {available} connected.");
        else
            Debug.Log($"[MultiDisplayActivator] Activated Displays 1-{count} of {available} connected.");
    }
}
