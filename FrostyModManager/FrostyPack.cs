using Frosty.Core;
using Frosty.Core.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;

namespace FrostyModManager
{
    public class FrostyPack
    {
        public string Name { get; }
        public List<FrostyAppliedMod> AppliedMods { get; } = new List<FrostyAppliedMod>();
        public event RoutedEventHandler AppliedModsUpdated;

        public FrostyPack(string inName)
        {
            Name = inName;
        }

        public void Refresh()
        {
            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        public void AddMod(IFrostyMod mod, bool isEnabled = true, string backupFileName = "")
        {
            int index = AppliedMods.FindIndex((FrostyAppliedMod a) => a.Mod != null ? a.Mod == mod : a.ModName == backupFileName);
            if (index != -1)
                return;

            // if mod is null and couldn't be found, create a FrostyAppliedMod with IsFound to false
            if (mod != null)
                AppliedMods.Add(new FrostyAppliedMod(mod, isEnabled));
            else
                AppliedMods.Add(new FrostyAppliedMod(backupFileName, isEnabled));

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        public void RemoveMod(FrostyAppliedMod mod)
        {
            AppliedMods.Remove(mod);
            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        private const int MaxUndoSteps = 100;
        private readonly List<List<FrostyAppliedMod>> undoStack = new List<List<FrostyAppliedMod>>();

        public bool CanUndo => undoStack.Count > 0;

        /// <summary>Remembers the current mod order so the next move can be undone.</summary>
        private int undoGroupDepth;

        /// <summary>Groups several moves (for example a 5 step move) into a single undo step.</summary>
        public void BeginUndoGroup()
        {
            PushUndo();
            undoGroupDepth++;
        }

        public void EndUndoGroup()
        {
            if (undoGroupDepth > 0)
                undoGroupDepth--;
        }

        private void PushUndo()
        {
            if (undoGroupDepth > 0)
                return;

            undoStack.Add(new List<FrostyAppliedMod>(AppliedMods));
            if (undoStack.Count > MaxUndoSteps)
                undoStack.RemoveAt(0);
        }

        /// <summary>Reverts the most recent move. Mods added or removed since then are kept as they are.</summary>
        public bool UndoLastMove()
        {
            if (undoStack.Count == 0)
                return false;

            List<FrostyAppliedMod> previous = undoStack[undoStack.Count - 1];
            undoStack.RemoveAt(undoStack.Count - 1);

            // skip steps that did not actually change the order
            while (previous.SequenceEqual(AppliedMods) && undoStack.Count > 0)
            {
                previous = undoStack[undoStack.Count - 1];
                undoStack.RemoveAt(undoStack.Count - 1);
            }

            List<FrostyAppliedMod> restored = new List<FrostyAppliedMod>();
            HashSet<FrostyAppliedMod> current = new HashSet<FrostyAppliedMod>(AppliedMods);
            foreach (FrostyAppliedMod mod in previous)
            {
                if (current.Remove(mod))
                    restored.Add(mod);
            }
            // anything that was added after the snapshot goes to the end
            foreach (FrostyAppliedMod mod in AppliedMods)
            {
                if (current.Contains(mod))
                    restored.Add(mod);
            }

            AppliedMods.Clear();
            AppliedMods.AddRange(restored);

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
            return true;
        }

        public void MoveModUp(FrostyAppliedMod mod)
        {
            PushUndo();
            int index = AppliedMods.FindIndex((FrostyAppliedMod a) => a == mod);

            if (index <= 0)
                return;

            AppliedMods.RemoveAt(index);
            AppliedMods.Insert(--index, mod);

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        public void MoveModTop(FrostyAppliedMod mod)
        {
            PushUndo();
            int index = AppliedMods.FindIndex((FrostyAppliedMod a) => a == mod);

            AppliedMods.RemoveAt(index);
            index = 0;
            AppliedMods.Insert(index, mod);

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        public void MoveModDown(FrostyAppliedMod mod)
        {
            PushUndo();
            int index = AppliedMods.FindIndex((FrostyAppliedMod a) => a == mod);

            if (index >= AppliedMods.Count - 1)
                return;

            AppliedMods.RemoveAt(index);
            AppliedMods.Insert(++index, mod);

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        public void MoveModBottom(FrostyAppliedMod mod)
        {
            PushUndo();
            int index = AppliedMods.FindIndex((FrostyAppliedMod a) => a == mod);

            if (index >= AppliedMods.Count)
                return;

            AppliedMods.RemoveAt(index);
            index = AppliedMods.Count;
            AppliedMods.Insert(index, mod);

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        /// <summary>
        /// Moves a block of mods so that the block starts at <paramref name="targetIndex"/>.
        /// The relative order of the moved mods is preserved, which makes this safe for
        /// shift-selected drag and drop as well as the move to top/middle/bottom actions.
        /// </summary>
        public void MoveModsToIndex(dynamic mods, int targetIndex)
        {
            PushUndo();
            List<FrostyAppliedMod> moving = new List<FrostyAppliedMod>();
            foreach (FrostyAppliedMod mod in mods)
            {
                if (mod != null && AppliedMods.Contains(mod) && !moving.Contains(mod))
                    moving.Add(mod);
            }

            if (moving.Count == 0)
                return;

            // keep the dragged block in its current on-screen order
            moving.Sort((a, b) => AppliedMods.IndexOf(a).CompareTo(AppliedMods.IndexOf(b)));

            int clampedTarget = Math.Max(0, Math.Min(targetIndex, AppliedMods.Count));

            // every moved mod that currently sits above the drop point shifts the
            // insertion position down by one once it has been removed
            int removedBeforeTarget = 0;
            foreach (FrostyAppliedMod mod in moving)
            {
                if (AppliedMods.IndexOf(mod) < clampedTarget)
                    removedBeforeTarget++;
            }

            foreach (FrostyAppliedMod mod in moving)
                AppliedMods.Remove(mod);

            AppliedMods.InsertRange(clampedTarget - removedBeforeTarget, moving);

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        public void MoveModsUp(dynamic mods)
        {
            PushUndo();
            List<int> indices = new List<int>(mods.Count);
            foreach (FrostyAppliedMod mod in mods)
            {
                int index = AppliedMods.FindIndex((FrostyAppliedMod a) => a == mod);

                if (index <= 0)
                    return;

                indices.Add(index);
            }
            indices.Sort();

            for (int i = 0; i < indices.Count; i++)
            {
                FrostyAppliedMod mod = AppliedMods[indices[i]];
                AppliedMods.RemoveAt(indices[i]);
                AppliedMods.Insert(indices[i] - 1, mod);
            }

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        public void MoveModsTop(dynamic mods)
        {
            PushUndo();
            List<int> indices = new List<int>(mods.Count);
            foreach (FrostyAppliedMod mod in mods)
            {
                int index = AppliedMods.FindIndex((FrostyAppliedMod a) => a == mod);

                if (index <= 0)
                    return;

                indices.Add(index);
            }
            indices.Sort();

            for (int i = 0; i < indices.Count; i++)
            {
                FrostyAppliedMod mod = AppliedMods[indices[i]];
                AppliedMods.RemoveAt(indices[i]);
                AppliedMods.Insert(i, mod);
            }

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        public void MoveModsDown(dynamic mods)
        {
            PushUndo();
            List<int> indices = new List<int>(mods.Count);
            foreach (FrostyAppliedMod mod in mods)
            {
                int index = AppliedMods.FindIndex((FrostyAppliedMod a) => a == mod);

                if (index >= AppliedMods.Count - 1)
                    return;

                indices.Add(index);
            }
            indices.Sort();

            for (int i = indices.Count - 1; i >= 0; i--)
            {
                FrostyAppliedMod mod = AppliedMods[indices[i]];
                AppliedMods.RemoveAt(indices[i]);
                AppliedMods.Insert(indices[i] + 1, mod);
            }

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        public void MoveModsBottom(dynamic mods)
        {
            PushUndo();
            List<int> indices = new List<int>(mods.Count);
            foreach (FrostyAppliedMod mod in mods)
            {
                int index = AppliedMods.FindIndex((FrostyAppliedMod a) => a == mod);

                if (index >= AppliedMods.Count - 1)
                    return;

                indices.Add(index);
            }
            indices.Sort();

            for (int i = indices.Count - 1; i >= 0; i--)
            {
                FrostyAppliedMod mod = AppliedMods[indices[i]];
                AppliedMods.RemoveAt(indices[i]);
                AppliedMods.Insert(AppliedMods.Count, mod);
            }

            Config.Add(Name, ToConfigString(), ConfigScope.Pack);
            //Config.Add("Profiles", Name, ToConfigString());
            AppliedModsUpdated?.Invoke(this, new RoutedEventArgs());
        }

        private string ToConfigString()
        {
            StringBuilder sb = new StringBuilder();
            if (AppliedMods.Count > 0)
            {
                foreach (FrostyAppliedMod mod in AppliedMods)
                {
                    // append backup file name is mod isn't found
                    if (mod.Mod != null)
                        sb.Append(mod.Mod.Filename + ":" + mod.IsEnabled + "|");
                    else
                        sb.Append(mod.BackupFileName + ":" + mod.IsEnabled + "|");
                }

                sb.Remove(sb.Length - 1, 1);
            }
            return sb.ToString();
        }
    }
}