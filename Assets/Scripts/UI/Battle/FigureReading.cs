using System.Collections.Generic;
using Crookedile.Gameplay.Battle;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// A figure in the battle that can be highlighted to read every status on it at once: the player, an enemy or the
    /// rival. The gamepad's stand-in for hovering each status chip.
    /// </summary>
    public interface IReadableFigure
    {
        /// <summary>False when there is nobody to read: a defeated enemy, a fight with no rival.</summary>
        bool CanRead { get; }

        string ReadName { get; }

        /// <summary>Where the figure stands. Focus steps from here, and the read-out opens beside it.</summary>
        RectTransform ReadAnchor { get; }

        /// <summary>One entry per status, those folded out of the chip row included; empty when there are none.</summary>
        List<(string title, string description)> ReadOut();

        /// <summary>The figure is now being read, or no longer is.</summary>
        void SetRead(bool read);
    }

    /// <summary>The one figure being read. Figures outline themselves while it is them.</summary>
    public static class FigureReading
    {
        public static IReadableFigure Current { get; private set; }

        public static void Read(IReadableFigure figure)
        {
            if (Current == figure)
                return;
            if (Current is Object old && old != null)
                Current.SetRead(false);
            Current = figure;
            figure?.SetRead(true);
        }

        /// <summary>Every active status as a tooltip entry, with its stacks in the title as the chip's badge shows them.</summary>
        public static List<(string title, string description)> Statuses(StatusEffectManager statuses)
        {
            var entries = new List<(string title, string description)>();
            if (statuses == null)
                return entries;
            foreach (var status in statuses.ActiveEffects)
                if (status.Stacks > 0)
                    entries.Add(
                        (
                            status.Stacks > 1 ? $"{status.DisplayName} {status.Stacks}" : status.DisplayName,
                            status.Description
                        )
                    );
            return entries;
        }
    }
}
