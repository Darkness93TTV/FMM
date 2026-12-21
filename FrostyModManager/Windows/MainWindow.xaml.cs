using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Frosty.Controls;
using System.IO;
using System.Globalization;
using FrostySdk;
using FrostySdk.Interfaces;
using Microsoft.Win32;
using FrostySdk.IO;
using Frosty.ModSupport;
using FrostyModManager.Controls;
using FrostyModManager.Compression;
using System.Text;
using System.ComponentModel;
using Frosty.Hash;
using System.Threading;
using Frosty.Core.Mod;
using Frosty.Core;
using Frosty.Core.Windows;
using FrostySdk.Managers;
using Frosty.Core.IO;
using FrostyCore;
using Frosty.Core.Controls;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using System.Threading.Tasks;
using System.Media;

namespace FrostyModManager
{
    public static class Helpers
    {
        public static DependencyObject FindVisualAncestor(this DependencyObject wpfObject, Predicate<DependencyObject> condition)
        {
            while (wpfObject != null)
            {
                if (condition(wpfObject))
                {
                    return wpfObject;
                }

                wpfObject = VisualTreeHelper.GetParent(wpfObject);
            }

            return null;
        }
    }

    public class ModDescriptionConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            IFrostyMod mod = (IFrostyMod)value;
            if (!mod.HasWarnings)
                return mod.ModDetails.Description;

            string desc = "";
            foreach (string warning in mod.Warnings)
                desc += "(WARNING: " + warning + ")\n";
            desc += "\n";
            desc += mod.ModDetails.Description;
            return desc;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ModPrimaryActionTooltipConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            ModResourceInfo mri = (ModResourceInfo)value;
            List<ModAction> mods = (List<ModAction>)mri.Mods;
            string modName = (string)parameter;

            int index = mods.FindIndex((ModAction a) => a.Name == modName);
            if (index != -1)
            {
                var modAction = mods[index];
                switch (modAction.PrimaryAction)
                {
                    case ModPrimaryActionType.None: return null;
                    case ModPrimaryActionType.Modify: return (index == mri.FirstModToModifyIndex) ? "Resource is initially modified by this mod" : "Resource is replaced by this mod";
                    case ModPrimaryActionType.Add: return (index == mri.FirstModToModifyIndex) ? "Resource is initially added by this mod" : "Resource is replaced by this mod";
                    case ModPrimaryActionType.Merge: return (index == mri.FirstModToModifyIndex) ? "Resource is initially modified by this mod" : "Resource is merged by this mod";
                }
            }

            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ModSecondaryActionTooltipConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            ModResourceInfo mri = (ModResourceInfo)value;
            List<ModAction> mods = (List<ModAction>)mri.Mods;
            string modName = (string)parameter;

            int index = mods.FindIndex((ModAction a) => a.Name == modName);
            if (index != -1)
            {
                var modAction = mods[index];
                if (modAction.SecondaryAction == ModSecondaryActionType.AddToBundle)
                    return "Resource is added to other bundle(s) by this mod";
            }

            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ModPrimaryActionConverter : IValueConverter
    {
        private static ImageSource blankSource = null;
        private static ImageSource primaryActionModifySource = new ImageSourceConverter().ConvertFromString("pack://application:,,,/FrostyModManager;component/Images/PrimaryActionModify.png") as ImageSource;
        private static ImageSource primaryActionReplaceSource = new ImageSourceConverter().ConvertFromString("pack://application:,,,/FrostyModManager;component/Images/PrimaryActionReplace.png") as ImageSource;
        private static ImageSource primaryActionAddSource = new ImageSourceConverter().ConvertFromString("pack://application:,,,/FrostyModManager;component/Images/PrimaryActionAdd.png") as ImageSource;
        private static ImageSource primaryActionMergeSource = new ImageSourceConverter().ConvertFromString("pack://application:,,,/FrostyModManager;component/Images/PrimaryActionMerge.png") as ImageSource;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            ModResourceInfo mri = (ModResourceInfo)value;
            List<ModAction> mods = (List<ModAction>)mri.Mods;
            string modName = (string)parameter;

            int index = mods.FindIndex((ModAction a) => a.Name == modName);
            if (index != -1)
            {
                var modAction = mods[index];
                switch (modAction.PrimaryAction)
                {
                    case ModPrimaryActionType.None: return blankSource;
                    case ModPrimaryActionType.Modify: return (index == mri.FirstModToModifyIndex) ? primaryActionModifySource : primaryActionReplaceSource;
                    case ModPrimaryActionType.Add: return (index == mri.FirstModToModifyIndex) ? primaryActionAddSource : primaryActionReplaceSource;
                    case ModPrimaryActionType.Merge: return (index == mri.FirstModToModifyIndex) ? primaryActionModifySource : primaryActionMergeSource;
                }
            }

            return blankSource;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ModSecondaryActionConverter : IValueConverter
    {
        private static readonly ImageSource BlankSource = null;
        private static readonly ImageSource SecondaryActionAddSource = new ImageSourceConverter().ConvertFromString("pack://application:,,,/FrostyModManager;component/Images/SecondaryActionAdd.png") as ImageSource;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            ModResourceInfo mri = (ModResourceInfo)value;
            List<ModAction> mods = (List<ModAction>)mri.Mods;
            string modName = (string)parameter;

            int index = mods.FindIndex((ModAction a) => a.Name == modName);
            if (index != -1)
            {
                var modAction = mods[index];
                if (modAction.SecondaryAction == ModSecondaryActionType.AddToBundle)
                    return SecondaryActionAddSource;
            }

            return BlankSource;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public enum ModPrimaryActionType
    {
        None,
        Modify,
        Add,
        Merge
    }
    public enum ModSecondaryActionType
    {
        None,
        AddToBundle
    }

    public class ModAction
    {
        public ModPrimaryActionType PrimaryAction;
        public ModSecondaryActionType SecondaryAction;
        public string Name;
    }

    public struct ConflictEntry
    {
        public string ResType;
        public string ResName;
        public string ModName;
        public ModPrimaryActionType Action;
        public List<int> AddedBundles;
        public int Hash;
    }

    public class ModResourceInfo
    {
        public string Name { get; }
        public string Type { get; }

        public IEnumerable<ModAction> Mods => mods;
        public int ModCount => mods.Count;
        public int FirstModToModifyIndex { get; private set; } = -1;

        private readonly List<ModAction> mods = new List<ModAction>(2);
        private HashSet<int> addBundles;

        public ModResourceInfo(string n, string t)
        {
            Name = n;
            Type = t;
        }

        public void AddMod(string m, ModPrimaryActionType primaryAction, IEnumerable<int> modAddBundles)
        {
            bool isAdded = false;
            if (modAddBundles != null)
            {
                if (addBundles == null)
                    addBundles = new HashSet<int>();
                foreach (int addBundle in modAddBundles)
                {
                    if (addBundles.Add(addBundle))
                        isAdded = true;
                }
            }

            mods.Add(new ModAction() { Name = m, PrimaryAction = primaryAction, SecondaryAction = (isAdded) ? ModSecondaryActionType.AddToBundle : ModSecondaryActionType.None });
            if (FirstModToModifyIndex == -1)
            {
                if (primaryAction != ModPrimaryActionType.None)
                    FirstModToModifyIndex = mods.Count - 1;
            }
        }
    }

    public class PackManifest
    {
        public string name;

        public string managerVersion;
        public int version;
        public List<string> mods;
    }

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : FrostyWindow
    {
        private List<IFrostyMod> availableMods = new List<IFrostyMod>();
        private List<FrostyPack> packs = new List<FrostyPack>();
        private FrostyPack selectedPack;
        private FileSystem fs;
        private DirectoryInfo modsDir = new DirectoryInfo(Path.Combine("Mods", ProfilesLibrary.ProfileName));

        private static int manifestVersion = 1;

        public MainWindow()
        {
            InitializeComponent();
            TaskbarItemInfo = new System.Windows.Shell.TaskbarItemInfo();

            tabContent.HeaderControl = tabControl;
            availableModsTabContent.HeaderControl = availableModsTabControl;
        }

        private void FrostyWindow_FrostyLoaded(object sender, EventArgs e)
        {
            (App.Logger as FrostyLogger).AddBinding(tb, TextBox.TextProperty);

            string gamePath = Config.Get<string>("GamePath", "", ConfigScope.Game);

            StartFilePrewarm(Config.Get<string>("GamePath", "", ConfigScope.Game));
            //string gamePath = Config.Get<string>("Init", "GamePath", "");
            //string gameProfileName = Config.Get<string>("Init", "Profile", "");

            //if (!ProfilesLibrary.Initialize(gameProfileName))
            //{
            //    FrostyMessageBox.Show("There was an error when trying to load game using specified profile.", "Frosty Mod Manager");
            //    Closing -= FrostyWindow_Closing;
            //    Close();
            //    return;
            //}

            if (!ProfilesLibrary.EnableExecution)
            {
                FrostyMessageBox.Show("The selected profile is a read-only profile, and therefore cannot be loaded in the mod manager", "Frosty Mod Manager");
                Closing -= FrostyWindow_Closing;
                Close();
                return;
            }

            fs = new FileSystem(gamePath);
            //fs = new FileSystem(Config.Get<string>("Init", "GamePath", ""));
            foreach (FileSystemSource source in ProfilesLibrary.Sources)
                fs.AddSource(source.Path, source.SubDirs);
            fs.Initialize();

            Config.Save();
            //Config.Save(App.configFilename);
            Title = "Frosty Mod Manager - Darkness93_TTV Custom";

            TypeLibrary.Initialize();
            App.PluginManager.Initialize();

            LoadMenuExtensions();

            if (Directory.Exists(Config.Get<string>("CustomModsDirectory", "")))
            {
                modsDir = new DirectoryInfo(Path.Combine(Config.Get<string>("CustomModsDirectory", ""), ProfilesLibrary.ProfileName));
            }
            else
            {
                App.Logger.Log("Custom Mods Directory does not exist, using default instead");
            }

            FrostyTaskWindow.Show("Loading Mods", "", (task) =>
            {
                if (!modsDir.Exists)
                    Directory.CreateDirectory(modsDir.FullName);

                int currentMod = 0;
                int totalMods = modsDir.EnumerateFiles().Count();

                // load mods
                Parallel.ForEach(modsDir.EnumerateFiles(), fi =>
                {
                    if (fi.Extension == ".fbmod")
                    {
                        int retCode = 0;
                        using (FileStream stream = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read))
                            retCode = VerifyMod(stream);

                        if (retCode >= 0)
                        {
                            try
                            {
                                // all good
                                AddMod(fi.FullName, (retCode & 0x8000) != 0 ? 1 : 0);
                            }
                            catch (FrostyModLoadException)
                            {
                                // failed to load for whatever reason
                                File.Delete(fi.FullName);
                                File.Delete(fi.FullName.Replace(".fbmod", "_01.archive"));
                            }
                        }
                        else if (retCode == -3)
                        {
                            // bad mod. delete it
                            File.Delete(fi.FullName);
                            File.Delete(fi.FullName.Replace(".fbmod", "_01.archive"));
                        }
                    }
                    task.TaskLogger.Log("progress:" + currentMod++ / (float)totalMods * 100d);
                });
                // load collections
                Parallel.ForEach(modsDir.EnumerateFiles(), fi =>
                {
                    if (fi.Extension == ".fbcollection")
                    {
                        AddCollection(fi.FullName, 0);
                    }
                    task.TaskLogger.Log("progress:" + currentMod++ / (float)totalMods * 100d);
                });
            });
            availableMods = availableMods.OrderBy(o => o.Filename).ToList();
            availableModsList.ItemsSource = availableMods;

            recentModsCount = Math.Max(1, Config.Get<int>("RecentModsShown", 10, ConfigScope.Game));
            recentCountTextBox.Text = recentModsCount.ToString();
            ApplyAvailableModsView();

            foreach (string packName in Config.EnumerateKeys(ConfigScope.Pack))
            //foreach (string profileName in Config.EnumerateKeys("Profiles"))
            {
                string values = Config.Get(packName, "", ConfigScope.Pack);
                //string values = Config.Get<string>("Profiles", profileName, "");
                string[] valuesArray = values.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries);

                FrostyPack pack = new FrostyPack(packName);
                packs.Add(pack);

                for (int i = 0; i < valuesArray.Length; i++)
                {
                    string[] modEnabledPair = valuesArray[i].Split(new char[] { ':' }, StringSplitOptions.RemoveEmptyEntries);
                    string backupFileName = modEnabledPair[0];
                    bool isEnabled = bool.Parse(modEnabledPair[1]);

                    IFrostyMod mod = availableMods.Find((IFrostyMod a) => a.Filename == modEnabledPair[0]);
                    if (mod == null)
                    {
                        List<IFrostyMod> collections = availableMods.FindAll((IFrostyMod a) => a is FrostyModCollection);
                        foreach (FrostyModCollection collection in collections)
                        {
                            mod = collection.Mods.Find((FrostyMod a) => a.Filename == modEnabledPair[0]);
                            if (mod != null)
                                break;
                        }
                    }

                    pack.AddMod(mod, isEnabled, backupFileName);
                }
            }

            SeedModAddedDates();

            if (packs.Count == 0)
                AddPack("Default");
            packsComboBox.ItemsSource = packs;

            if (App.LaunchGameImmediately)
            {
                int index = packs.FindIndex((FrostyPack a) => a.Name.Equals(App.LaunchProfile, StringComparison.OrdinalIgnoreCase));
                if (index == -1)
                {
                    FrostyMessageBox.Show(string.Format("Unable to find pack with name {0}. Launch request cancelled", App.LaunchProfile), "Frosty Mod Manager");
                    App.LaunchGameImmediately = false;
                }
                else
                {
                    packsComboBox.SelectedIndex = index;
                    launchButton_Click(this, new RoutedEventArgs());
                    return;
                }
            }

            if (toolsMenuItem.Items.Count != 0)
                toolsMenuItem.Items.Add(new Separator());

            MenuItem optionsMenuItem = new MenuItem()
            {
                Header = "Options",
                Icon = new Image() { Source = new ImageSourceConverter().ConvertFromString("pack://application:,,,/FrostyCore;component/Images/Settings.png") as ImageSource },
            };
            optionsMenuItem.Click += optionsMenuItem_Click;
            toolsMenuItem.Items.Add(optionsMenuItem);

            string selectedProfileName = Config.Get<string>("SelectedPack", "", ConfigScope.Game);
            //string selectedProfileName = Config.Get<string>("Application", "SelectedProfile", "");
            int selectedIndex = 0;
            if (selectedProfileName != null)
            {
                selectedIndex = packs.FindIndex((FrostyPack a) => a.Name == selectedProfileName);
                if (selectedIndex == -1)
                    selectedIndex = 0;
            }
            packsComboBox.SelectedIndex = selectedIndex;

            if (Config.Get("CollapseCategories", false))
            {
            }

            LoadedPluginsList.ItemsSource = App.PluginManager.Plugins;

            if (Config.Get("ApplyModOrder", "List") == "List")
            {
                orderComboBox.SelectedIndex = 0;
            }
            else if (Config.Get("ApplyModOrder", "List") == "Priority")
            {
                orderComboBox.SelectedIndex = 1;
            }

            GC.Collect();
        }

        private void addProfileButton_Click(object sender, RoutedEventArgs e)
        {
            AddProfileWindow win = new AddProfileWindow();
            win.ShowDialog();

            if (win.DialogResult == true)
            {
                AddPack(win.ProfileName);
            }
        }

        private void packsComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            selectedPack = packsComboBox.SelectedItem as FrostyPack;
            appliedModsList.ItemsSource = selectedPack?.AppliedMods;

            if (selectedPack == null)
                return;

            selectedPack.AppliedModsUpdated += SelectedProfile_AppliedModsUpdated;
            selectedPack.Refresh();

            Config.Add("SelectedPack", selectedPack.Name, ConfigScope.Game);
            //Config.Add("Application", "SelectedProfile", selectedProfile.Name);
        }

        private void removeProfileButton_Click(object sender, RoutedEventArgs e)
        {
            if (packsComboBox.Items.Count == 1)
            {
                FrostyMessageBox.Show("There must be at least one active pack", "Frosty Mod Manager");
                return;
            }

            if (FrostyMessageBox.Show("Are you sure you want to delete this pack?", "Frosty Mod Manager", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                Config.Remove(selectedPack.Name, ConfigScope.Pack);
                //Config.Remove("Profiles", selectedProfile.Name);
                packs.Remove(selectedPack);

                DirectoryInfo di = new DirectoryInfo(fs.BasePath + "ModData\\" + selectedPack.Name);
                if (di.Exists)
                    di.Delete(true);


                packsComboBox.Items.Refresh();
                packsComboBox.SelectedIndex = 0;
            }
        }

        private void packRename_Click(object sender, RoutedEventArgs e) {

            AddProfileWindow win = new AddProfileWindow("Rename Pack");
            win.ShowDialog();

            if (win.DialogResult == true) {
                string newPackName = win.ProfileName;
                var oldPack = selectedPack;

                FrostyPack existingPack = packs.Find((FrostyPack a) => {
                    return a.Name.CompareTo(newPackName) == 0;
                });

                if (existingPack == null) {
                    FrostyPack newPack = new FrostyPack(newPackName);
                    foreach (var mod in oldPack.AppliedMods) {
                        newPack.AppliedMods.Add(mod);
                    }

                    Config.Add(newPackName, ConfigScope.Pack);
                    Config.Remove(oldPack.Name, ConfigScope.Pack);

                    packs.Add(newPack);
                    packs.Remove(oldPack);

                    packsComboBox.Items.Refresh();
                    packsComboBox.SelectedItem = newPack;
                }
                else FrostyMessageBox.Show("A pack with the same name already exists", "Frosty Mod Manager");

            }
        }

        private void packDuplicate_Click(object sender, RoutedEventArgs e) {

            AddProfileWindow win = new AddProfileWindow("Duplicate Pack");
            win.ShowDialog();

            if (win.DialogResult == true) {
                string newPackName = win.ProfileName;
                var oldPack = selectedPack;

                FrostyPack existingPack = packs.Find((FrostyPack a) => {
                    return a.Name.CompareTo(newPackName) == 0;
                });

                if (existingPack == null) {
                    Config.Add(newPackName, ConfigScope.Pack);

                    FrostyPack newPack = new FrostyPack(newPackName);
                    foreach (var mod in oldPack.AppliedMods) {
                        newPack.AppliedMods.Add(mod);
                    }

                    packs.Add(newPack);

                    packsComboBox.Items.Refresh();
                    packsComboBox.SelectedItem = newPack;
                }
                else FrostyMessageBox.Show("A pack with the same name already exists", "Frosty Mod Manager");
            }
        }

        private void removeButton_Click(object sender, RoutedEventArgs e)
        {
            int selectedIndex = appliedModsList.SelectedIndex;

            foreach (FrostyAppliedMod mod in appliedModsList.SelectedItems)
                selectedPack.RemoveMod(mod);

            appliedModsList.Items.Refresh();

            appliedModsList.SelectedIndex = selectedIndex;
            updateAppliedModButtons();
        }

        private void upButton_Click(object sender, RoutedEventArgs e)
        {
            selectedPack.BeginUndoGroup();
            try
            {
            if (orderComboBox.SelectedIndex == 0)
            {
                for (int i = 0; i < (Keyboard.IsKeyDown(Key.LeftShift) ? 4 : 1); i++)
                {
                    selectedPack.MoveModsUp(appliedModsList.SelectedItems);
                }

                if (Keyboard.IsKeyDown(Key.LeftShift) && Keyboard.IsKeyDown(Key.LeftCtrl))
                {
                    selectedPack.MoveModsTop(appliedModsList.SelectedItems);
                }
            }
            else if (orderComboBox.SelectedIndex == 1)
            {
                for (int i = 0; i < (Keyboard.IsKeyDown(Key.LeftShift) ? 4 : 1); i++)
                {
                    selectedPack.MoveModsDown(appliedModsList.SelectedItems);
                }

                if (Keyboard.IsKeyDown(Key.LeftShift) && Keyboard.IsKeyDown(Key.LeftCtrl))
                {
                    selectedPack.MoveModsBottom(appliedModsList.SelectedItems);
                }
            }
            }
            finally
            {
                selectedPack.EndUndoGroup();
            }

            appliedModsList.Items.Refresh();

            updateAppliedModButtons();
        }

        private void downButton_Click(object sender, RoutedEventArgs e)
        {
            selectedPack.BeginUndoGroup();
            try
            {
            if (orderComboBox.SelectedIndex == 0)
            {
                for (int i = 0; i < (Keyboard.IsKeyDown(Key.LeftShift) ? 4 : 1); i++)
                {
                    selectedPack.MoveModsDown(appliedModsList.SelectedItems);
                }

                if (Keyboard.IsKeyDown(Key.LeftShift) && Keyboard.IsKeyDown(Key.LeftCtrl))
                {
                    selectedPack.MoveModsBottom(appliedModsList.SelectedItems);
                }
            }
            else if (orderComboBox.SelectedIndex == 1)
            {
                for (int i = 0; i < (Keyboard.IsKeyDown(Key.LeftShift) ? 4 : 1); i++)
                {
                    selectedPack.MoveModsUp(appliedModsList.SelectedItems);
                }

                if (Keyboard.IsKeyDown(Key.LeftShift) && Keyboard.IsKeyDown(Key.LeftCtrl))
                {
                    selectedPack.MoveModsTop(appliedModsList.SelectedItems);
                }
            }
            }
            finally
            {
                selectedPack.EndUndoGroup();
            }

            appliedModsList.Items.Refresh();

            updateAppliedModButtons();
        }

        private void launchButton_Click(object sender, RoutedEventArgs e)
        {
            Config.Save();
            //Config.Save(App.configFilename);

            // initialize
            Frosty.Core.App.FileSystem = new FileSystem(Config.Get<string>("GamePath", "", ConfigScope.Game));
            //FileSystem fs = new FileSystem(Config.Get<string>("Init", "GamePath", ""));
            foreach (FileSystemSource source in ProfilesLibrary.Sources)
                Frosty.Core.App.FileSystem.AddSource(source.Path, source.SubDirs);
            Frosty.Core.App.FileSystem.Initialize();

            // Set selected pack
            App.SelectedPack = selectedPack.Name;

            // get all applied mods
            List<string> modPaths = new List<string>();
            foreach (FrostyAppliedMod mod in selectedPack.AppliedMods)
            {
                if (mod.IsFound && mod.IsEnabled)
                    modPaths.Add(mod.Mod.Filename);
            }

            // combine stored args with launch args
            string additionalArgs = Config.Get<string>("CommandLineArgs", "", ConfigScope.Game) + " ";
            //string additionalArgs = Config.Get<string>("Init", "AdditionalArgs", "") + " ";
            additionalArgs += App.LaunchArgs;

            // setup ability to cancel the process
            CancellationTokenSource cancelToken = new CancellationTokenSource();

            // launch
            int retCode = 0;
            FrostyTaskWindow.Show("Launching", "", (task) =>
            {
                try
                {
                    foreach (var executionAction in App.PluginManager.ExecutionActions)
                        executionAction.PreLaunchAction(task.TaskLogger, PluginManagerType.ModManager, cancelToken.Token);

                    FrostyModExecutor modExecutor = new FrostyModExecutor();
                    retCode = modExecutor.Run(fs, cancelToken.Token, task.TaskLogger, modsDir.FullName, App.SelectedPack, additionalArgs.Trim(), modPaths.ToArray());

                    foreach (var executionAction in App.PluginManager.ExecutionActions)
                        executionAction.PostLaunchAction(task.TaskLogger, PluginManagerType.ModManager, cancelToken.Token);
                }
                catch (OperationCanceledException)
                {
                    retCode = -1;

                    foreach (var executionAction in App.PluginManager.ExecutionActions)
                        executionAction.PostLaunchAction(task.TaskLogger, PluginManagerType.ModManager, cancelToken.Token);

                    // process was cancelled
                    App.Logger.Log("Launch Cancelled");
                }

            }, showCancelButton: true, cancelCallback: (task) => cancelToken.Cancel());

            if (retCode != -1)
                WindowState = WindowState.Minimized;

            // kill the application if launched from the command line
            if (App.LaunchGameImmediately)
                Close();

            GC.Collect();
        }

        private void FrostyWindow_Closing(object sender, CancelEventArgs e)
            => Config.Save();
        //=> Config.Save(App.configFilename);

        private bool AddPack(string packName)
        {
            FrostyPack existingPack = packs.Find((FrostyPack a) =>
            {
                return a.Name.CompareTo(packName) == 0;
            });

            if (existingPack == null)
            {
                FrostyPack pack = new FrostyPack(packName);

                packs.Add(pack);
                packsComboBox.Items.Refresh();
                packsComboBox.SelectedItem = pack;

                Config.Add(pack.Name, "", ConfigScope.Pack);
                //Config.Add("Profiles", profile.Name, "");

                return true;
            }
            else
            {
                FrostyMessageBox.Show("A pack with the same name already exists", "Frosty Mod Manager");

                return false;
            }
        }

        private void enabledCheckBox_Checked(object sender, RoutedEventArgs e) => selectedPack.Refresh();

        private void installModButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "(All supported formats)|*.fbmod;*.rar;*.zip;*.7z;*.daimod" + "|*.fbmod (Frostbite Mod)|*.fbmod" + "|*.rar (Rar File)|*.rar" + "|*.zip (Zip File)|*.zip" + "|*.7z (7z File)|*.7z" + "|*.daimod (DragonAge Mod)|*.daimod",
                Title = "Install Mod",
                Multiselect = true
            };

            if (ofd.ShowDialog() == true)
            {
                InstallMods(ofd.FileNames);
            }

            ICollectionView view = CollectionViewSource.GetDefaultView(availableModsList.ItemsSource);
            view.Refresh();
        }

        private void uninstallModButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (IFrostyMod mod in availableModsList.SelectedItems)
            {
                FileInfo fi = new FileInfo(mod.Path);

                // remove from available list
                availableMods.Remove(mod);

                // remove from current pack
                int idx = selectedPack.AppliedMods.FindIndex((FrostyAppliedMod a) => a.Mod == mod);
                if (idx != -1)
                    selectedPack.AppliedMods.RemoveAt(idx);

                if (!fi.Exists)
                    continue;

                File.Delete(fi.FullName);

                if (mod is FrostyModCollection && Config.Get<bool>("DeleteCollectionMods", true))
                {
                    foreach (FrostyMod cmod in ((FrostyModCollection)mod).Mods)
                    {
                        fi = new FileInfo(cmod.Path);
                        File.Delete(fi.FullName);
                    }
                }
            }

            availableModsList.SelectedItem = null;
            ICollectionView view = CollectionViewSource.GetDefaultView(availableModsList.ItemsSource);
            view.Refresh();

            selectedPack.Refresh();
            appliedModsList.Items.Refresh();

            FrostyMessageBox.Show("Mod(s) has been successfully uninstalled", "Frosty Mod Manager");
        }

        private int VerifyMod(Stream stream)
        {
            using (DbReader reader = new DbReader(stream, null))
            {
                ulong magic = reader.ReadULong();
                if (magic != FrostyMod.Magic)
                {
                    reader.Position = 0;

                    DbObject modObj = reader.ReadDbObject();
                    if (modObj == null)
                        return -1;

                    if (modObj.GetValue<string>("gameProfile").ToLower() != ProfilesLibrary.ProfileName.ToLower())
                        return -2;

                    if (modObj.GetValue<int>("gameVersion") != fs.Head)
                        return 1;
                }
                else
                {
                    reader.Position = 0;
                    using (FrostyModReader modReader = new FrostyModReader(stream))
                    {
                        if (!modReader.IsValid)
                            return -1;

                        return modReader.GameVersion != fs.Head ? 0x8001 : 0x8000;
                    }
                }
            }

            return 0;
        }

        private FrostyMod AddMod(string modFilename, int format)
        {
            FrostyMod mod = null;
            if (format == 1)
            {
                mod = new FrostyMod(modFilename);
            }
            else
            {
                DbObject modObj = null;
                using (DbReader reader = new DbReader(new FileStream(modFilename, FileMode.Open, FileAccess.Read), null))
                    modObj = reader.ReadDbObject();

                mod = new FrostyMod(modFilename, modObj);
            }

            if (mod.GameVersion != fs.Head)
                mod.AddWarning("Mod was designed for a different game version");
            lock (availableMods)
            {
                availableMods.Add(mod);
            }

            return mod;
        }

        private FrostyModCollection AddCollection(string collectionFilename, int format)
        {
            FrostyModCollection collection = null;
            try
            {
                collection = new FrostyModCollection(collectionFilename);
            }
            catch (Exception e)
            {
                FrostyMessageBox.Show(e.Message);
                return null;
            }

            foreach (FrostyMod mod in collection.Mods)
            {
                lock (availableMods)
                {
                    int index = availableMods.FindIndex((IFrostyMod a) => a.Filename == mod.Filename);
                    if (index != -1)
                    {
                        availableMods.RemoveAt(index);
                    }
                }
            }

            lock (availableMods) availableMods.Add(collection);

            return collection;
        }

        private void exitMenuItem_Click(object sender, RoutedEventArgs e)
            => Close();

        private void availableModsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if ((ListView)e.OriginalSource != availableModsList)
                availableModsList.SelectedIndex = -1;

            IFrostyMod mod = ((ListView)e.OriginalSource).SelectedItem as IFrostyMod;
            if (mod == null)
            {
                uninstallModButton.IsEnabled = false;
                addModButton.IsEnabled = false;

                if (tabControl.SelectedIndex == 1)
                    tabControl.SelectedIndex = 0;

                modDescTabItem.Visibility = Visibility.Collapsed;
                modDescTabItem.Content = null;

                return;
            }

            FrostyModDescription modDescPanel = new FrostyModDescription { Mod = mod };
            modDescPanel.ScreenshotClicked += ModDescPanel_ScreenshotClicked;

            modDescTabItem.Content = modDescPanel;
            modDescTabItem.Visibility = Visibility.Visible;

            uninstallModButton.IsEnabled = true;
            addModButton.IsEnabled = true;
        }

        private void ModDescPanel_ScreenshotClicked(object sender, ScreenshotButtonEventArgs e)
        {
            imagePanel.Visibility = Visibility.Visible;
            screenshotImage.Source = e.Screenshot;
        }

        private void largeScreenshot_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
                return;

            imagePanel.Visibility = Visibility.Collapsed;
        }

        private void FrostyWindow_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop, true))
            {
                string[] filenames = (string[])e.Data.GetData(DataFormats.FileDrop, true);
                InstallMods(filenames);

                ICollectionView view = CollectionViewSource.GetDefaultView(availableModsList.ItemsSource);
                view.Refresh();
            }
            else if (e.Data.GetFormats().Any(f => f == "FileContents"))
            {
                SystemSounds.Hand.Play();
                FrostyMessageBox.Show("Cannot import mod files that have not been extracted", "Frosty Mod Manager");
            }
        }

        private void InstallMods(string[] filenames)
        {
            IFrostyMod lastInstalledMod = null;
            List<ImportErrorInfo> errors = new List<ImportErrorInfo>();

            PackManifest packManifest = null;

            FrostyTaskWindow.Show("Installing Mods", "", (task) =>
            {
                List<string> collections = new List<string>();

                foreach (string filename in filenames)
                {
                    FileInfo fi = new FileInfo(filename);
                    task.Update(fi.Name);

                    try
                    {
                        if (IsCompressed(fi))
                        {
                            List<string> mods = new List<string>();
                            List<int> format = new List<int>();
                            List<string> archives = new List<string>();
                            int fbpacks = 0;

                            // create decompressor
                            IDecompressor decompressor = null;
                            if (fi.Extension == ".rar") decompressor = new RarDecompressor();
                            else if (fi.Extension == ".zip" || fi.Extension == ".fbpack") decompressor = new ZipDecompressor();
                            else if (fi.Extension == ".7z") decompressor = new SevenZipDecompressor();

                            try
                            {
                                // search out fbmods in archive
                                decompressor.OpenArchive(filename);
                                foreach (CompressedFileInfo compressedFi in decompressor.EnumerateFiles())
                                {

                                    if (compressedFi.Extension == ".fbpack")
                                    {
                                        //create temp file
                                        DirectoryInfo tempdir = new DirectoryInfo($"temp/");
                                        FileInfo tempfile = new FileInfo(tempdir + compressedFi.Filename);

                                        tempdir.Create();
                                        decompressor.DecompressToFile(tempfile.FullName);

                                        //install temp file
                                        Dispatcher.Invoke(() =>
                                        {
                                            InstallMods(new string[] { tempfile.FullName });
                                        });

                                        //delete temp files
                                        if (tempfile.Exists) tempfile.Delete();
                                        if (tempdir.Exists) tempdir.Delete();

                                        fbpacks++;
                                    }
                                    else if (compressedFi.Extension == ".fbcollection")
                                    {
                                        collections.Add(compressedFi.Filename);
                                    }
                                    else if (compressedFi.Extension == ".fbmod")
                                    {
                                        string modFilename = compressedFi.Filename;
                                        byte[] buffer = decompressor.DecompressToMemory();

                                        using (MemoryStream ms = new MemoryStream(buffer))
                                        {
                                            int retCode = VerifyMod(ms);
                                            if (retCode >= 0)
                                            {
                                                if ((retCode & 1) != 0)
                                                {
                                                    // continue with import (warning)
                                                    errors.Add(new ImportErrorInfo() { filename = modFilename, error = "Mod was designed for a different game version, it may or may not work.", isWarning = true });
                                                }

                                                // add mod
                                                mods.Add(compressedFi.Filename);
                                                format.Add((retCode & 0x8000) != 0 ? 1 : 0);
                                            }
                                            // ignore RetCode -1 here
                                            else if (retCode == -2)
                                            {
                                                errors.Add(new ImportErrorInfo() { filename = modFilename, error = "Mod was not designed for this game." });
                                            }
                                        }
                                    }
                                    else if (compressedFi.Extension == ".archive")
                                    {
                                        archives.Add(compressedFi.Filename);
                                    }
                                    else if (compressedFi.Filename == "manifest.json")
                                    {
                                        using (StreamReader reader = new StreamReader(compressedFi.Stream))
                                        {
                                            packManifest = JsonConvert.DeserializeObject<PackManifest>(reader.ReadToEnd());
                                        }
                                    }
                                }
                                decompressor.CloseArchive();
                            }
                            catch
                            {
                                errors.Add(new ImportErrorInfo() { filename = fi.Name, error = "Failed to read Archive." });
                            }

                            if (mods.Count == 0 && fbpacks == 0)
                            {
                                // no point continuing with this archive
                                errors.Add(new ImportErrorInfo() { filename = fi.Name, error = "Archive contains no installable mods." });
                                continue;
                            }

                            // remove any invalid mods
                            for (int i = 0; i < mods.Count; i++)
                            {
                                string mod = mods[i];
                                if (format[i] == 0)
                                {
                                    // old legacy format requires an archive
                                    if (!archives.Contains(mod.Replace(".fbmod", "_01.archive")))
                                    {
                                        errors.Add(new ImportErrorInfo() { filename = mod, error = "Mod is missing the archive component." });
                                        mods.RemoveAt(i);
                                        i--;
                                        continue;
                                    }
                                }

                                // check for existing mod of same name
                                FrostyMod existingMod = availableMods.Find((IFrostyMod a) => { return a.Filename.ToLower().CompareTo(mod.ToLower()) == 0; }) as FrostyMod;
                                if (existingMod != null)
                                {
                                    availableMods.Remove(existingMod);
                                    foreach (FileInfo archiveFi in modsDir.GetFiles(mod.Replace(".fbmod", "") + "*.archive"))
                                    {
                                        File.Delete(archiveFi.FullName);
                                    }
                                }
                            }

                            // remove unreferenced .archives
                            for (int i = 0; i < archives.Count; i++)
                            {
                                string archive = archives[i];
                                if (!mods.Contains(archive.Replace("_01.archive", ".fbmod")))
                                {
                                    archives.RemoveAt(i);
                                    i--;
                                }
                            }

                            if (mods.Count > 0)
                            {
                                // now actually decompress files
                                decompressor.OpenArchive(filename);
                                foreach (CompressedFileInfo compressedFi in decompressor.EnumerateFiles())
                                {
                                    if (mods.Contains(compressedFi.Filename) || archives.Contains(compressedFi.Filename))
                                    {
                                        decompressor.DecompressToFile(Path.Combine(modsDir.FullName, compressedFi.Filename));
                                    }
                                }

                                // and add them to the mod manager
                                for (int i = 0; i < mods.Count; i++)
                                {
                                    fi = new FileInfo(Path.Combine(modsDir.FullName, mods[i]));
                                    lastInstalledMod = AddMod(fi.FullName, format[i]);
                                }
                            }
                        }
                        else if (fi.Extension == ".daimod")
                        {
                            // special handling for DAI mod files
                            using (NativeReader reader = new NativeReader(new FileStream(fi.FullName, FileMode.Open)))
                            {
                                string magic = reader.ReadSizedString(8);
                                if (magic != "DAIMODV2")
                                {
                                    errors.Add(new ImportErrorInfo() { filename = fi.Name, error = "File is not a valid DAI Mod." });
                                    continue;
                                }

                                int unk = reader.ReadInt();
                                string name = reader.ReadNullTerminatedString();
                                string xml = reader.ReadNullTerminatedString();
                                string code = reader.ReadNullTerminatedString();

                                int resCount = reader.ReadInt();
                                List<byte[]> resources = new List<byte[]>();
                                List<bool> shouldWrite = new List<bool>();

                                for (int i = 0; i < resCount; i++)
                                {
                                    resources.Add(reader.ReadBytes(reader.ReadInt()));
                                    shouldWrite.Add(true);
                                }

                                string configValues = "";
                                if (code != "")
                                {
                                    Dispatcher.Invoke(() =>
                                    {
                                        ConfigWindow win = new ConfigWindow(code, resources, shouldWrite);
                                        win.ShowDialog();

                                        configValues = win.GetConfigValues();
                                    });
                                }

                                System.Xml.XmlDocument xmlDoc = new System.Xml.XmlDocument();
                                xmlDoc.LoadXml(xml);

                                System.Xml.XmlElement elem = xmlDoc["daimod"]["details"];
                                string newDesc = "(Converted from .daimod)\r\n\r\n" + elem["description"].InnerText + "\r\n\r\n" + configValues;

                                DbObject modObject = new DbObject();
                                modObject.AddValue("magic", "FBMODV3");
                                modObject.AddValue("gameProfile", ProfilesLibrary.ProfileName);
                                modObject.AddValue("gameVersion", 0);

                                modObject.AddValue("title", elem["name"].InnerText);
                                modObject.AddValue("author", elem["author"].InnerText);
                                modObject.AddValue("category", "DAI Mods");
                                modObject.AddValue("version", elem["version"].InnerText);
                                modObject.AddValue("description", newDesc);

                                DbObject resourcesList = new DbObject(false);
                                DbObject actionsList = new DbObject(false);
                                DbObject screenshotList = new DbObject(false);
                                long offset = 0;

                                int index = -1;
                                int actualIndex = 0;

                                foreach (System.Xml.XmlElement subElem in xmlDoc["daimod"]["resources"])
                                {
                                    index++;
                                    if (subElem.GetAttribute("action") == "remove")
                                        continue;

                                    int resId = int.Parse(subElem.GetAttribute("resourceId"));
                                    if (shouldWrite[resId] == false)
                                        continue;

                                    int resSize = resources[resId].Length;
                                    string type = subElem.GetAttribute("type");

                                    DbObject resource = new DbObject();
                                    resource.AddValue("name", subElem.GetAttribute("name"));
                                    resource.AddValue("type", type);

                                    resource.AddValue("sha1", new Sha1(subElem.GetAttribute("sha1")));
                                    resource.AddValue("originalSize", 0);
                                    resource.AddValue("compressedSize", resSize);
                                    resource.AddValue("archiveIndex", 1);
                                    resource.AddValue("archiveOffset", offset);
                                    resource.AddValue("shouldInline", false);

                                    string actionString = subElem.GetAttribute("action");
                                    if (type == "ebx" || type == "res")
                                    {
                                        resource.AddValue("uncompressedSize", int.Parse(subElem.GetAttribute("originalSize")));
                                        if (actionString != "add")
                                            resource.AddValue("originalSha1", new Sha1(subElem.GetAttribute("originalSha1")));
                                        actionString = "modify";

                                        if (type == "res")
                                        {
                                            resource.AddValue("resType", uint.Parse(subElem.GetAttribute("resType")));
                                            if (resource.GetValue<uint>("resType") == 0x5C4954A6)
                                                resource.SetValue("shouldInline", true);
                                            resource.AddValue("resRid", (ulong)long.Parse(subElem.GetAttribute("resRid")));

                                            string resMetaString = subElem.GetAttribute("meta");
                                            byte[] resMeta = new byte[resMetaString.Length / 2];
                                            for (int i = 0; i < resMeta.Length; i++)
                                                resMeta[i] = byte.Parse(resMetaString.Substring(i * 2, 2), NumberStyles.AllowHexSpecifier);

                                            resource.AddValue("resMeta", resMeta);
                                        }
                                    }
                                    else
                                    {
                                        string chunkid = subElem.GetAttribute("name");
                                        byte[] chunkidBytes = new byte[chunkid.Length / 2];
                                        for (int i = 0; i < chunkidBytes.Length; i++)
                                            chunkidBytes[i] = byte.Parse(chunkid.Substring(i * 2, 2), NumberStyles.AllowHexSpecifier);

                                        resource.SetValue("name", (new Guid(chunkidBytes)).ToString());
                                        resource.AddValue("rangeStart", uint.Parse(subElem.GetAttribute("rangeStart")));
                                        resource.AddValue("rangeEnd", uint.Parse(subElem.GetAttribute("rangeEnd")));
                                        resource.AddValue("logicalOffset", uint.Parse(subElem.GetAttribute("logicalOffset")));
                                        resource.AddValue("logicalSize", uint.Parse(subElem.GetAttribute("logicalSize")));
                                        resource.AddValue("h32", int.Parse(subElem.GetAttribute("chunkH32")));

                                        string meta = subElem.GetAttribute("meta");
                                        if (meta != "00")
                                        {
                                            resource.SetValue("firstMip", int.Parse(meta.Substring(20, 8), NumberStyles.HexNumber));
                                        }

                                        // add special chunks bundle
                                        DbObject action = new DbObject();
                                        action.AddValue("resourceId", resourcesList.Count - 1);
                                        action.AddValue("type", "add");
                                        action.AddValue("bundle", "chunks");
                                        actionsList.Add(action);
                                    }

                                    foreach (System.Xml.XmlElement bundleElem in xmlDoc["daimod"]["bundles"])
                                    {
                                        foreach (System.Xml.XmlElement entryElem in bundleElem["entries"])
                                        {
                                            int id = int.Parse(entryElem.GetAttribute("id"));
                                            if (id == index)
                                            {
                                                DbObject action = new DbObject();
                                                action.AddValue("resourceId", actualIndex);
                                                action.AddValue("type", actionString);
                                                action.AddValue("bundle", bundleElem.GetAttribute("name"));
                                                actionsList.Add(action);
                                            }
                                        }
                                    }

                                    resourcesList.Add(resource);
                                    offset += resSize;
                                    actualIndex++;
                                }

                                modObject.AddValue("screenshots", screenshotList);
                                modObject.AddValue("resources", resourcesList);
                                modObject.AddValue("actions", actionsList);

                                using (DbWriter writer = new DbWriter(new FileStream(Path.Combine(modsDir.FullName, fi.Name.Replace(".daimod", ".fbmod")), FileMode.Create)))
                                {
                                    writer.Write(modObject);
                                }
                                using (NativeWriter writer = new NativeWriter(new FileStream(Path.Combine(modsDir.FullName, fi.Name.Replace(".daimod", "_01.archive")), FileMode.Create)))
                                {
                                    for (int i = 0; i < resources.Count; i++)
                                    {
                                        if (shouldWrite[i])
                                            writer.Write(resources[i]);
                                    }
                                }

                                fi = new FileInfo(Path.Combine(modsDir.FullName, fi.Name.Replace(".daimod", ".fbmod")));
                                lastInstalledMod = AddMod(fi.FullName, 0);
                            }
                        }
                        else if (fi.Extension == ".fbcollection")
                        {
                            collections.Add(fi.Name);
                        }
                        else
                        {
                            // dont allow any files without fbmod extension
                            if (fi.Extension != ".fbmod")
                            {
                                if (fi.Extension == ".archive")
                                    continue;

                                errors.Add(new ImportErrorInfo() { filename = fi.Name, error = "File is not a valid Frosty Mod." });
                                continue;
                            }

                            // make sure mod is designed for current profile
                            bool newFormat = false;
                            using (FileStream stream = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read))
                            {
                                int retCode = VerifyMod(stream);
                                if ((retCode & 1) != 0)
                                {
                                    // continue with import (warning)
                                    errors.Add(new ImportErrorInfo { filename = fi.Name, error = "Mod was designed for a different game version, it may or may not work.", isWarning = true });
                                }
                                else if (retCode == -1)
                                {
                                    errors.Add(new ImportErrorInfo { filename = fi.Name, error = "File is not a valid Frosty Mod." });
                                }
                                else if (retCode == -2)
                                {
                                    errors.Add(new ImportErrorInfo { filename = fi.Name, error = "Mod was not designed for this game." });
                                    continue;
                                }
                                else if (retCode == -3)
                                {
                                    errors.Add(new ImportErrorInfo { filename = fi.Name, error = "Mod was found to be invalid and cannot be used" });
                                    continue;
                                }

                                if ((retCode & 0x8000) != 0)
                                    newFormat = true;
                            }

                            if (!newFormat)
                            {
                                // make sure mod has archive file
                                if (!File.Exists(fi.FullName.Replace(".fbmod", "_01.archive")))
                                {
                                    errors.Add(new ImportErrorInfo { filename = fi.Name, error = "Mod is missing the archive component." });
                                    continue;
                                }
                            }

                            // check for existing mod of same name
                            {
                                FrostyMod existingMod = availableMods.Find((IFrostyMod a) => a.Filename.ToLower().CompareTo(fi.Name.ToLower()) == 0) as FrostyMod;
                                if (existingMod != null)
                                {
                                    availableMods.Remove(existingMod);
                                    foreach (FileInfo archiveFi in modsDir.GetFiles(fi.Name.Replace(".fbmod", "") + "_*.archive"))
                                    {
                                        File.Delete(archiveFi.FullName);
                                    }
                                    File.Delete(modsDir.FullName + "/" + fi.Name);
                                }
                            }

                            // copy mod over
                            File.Copy(fi.FullName, Path.Combine(modsDir.FullName, fi.Name));
                            foreach (FileInfo archiveFi in fi.Directory.GetFiles(fi.Name.Replace(".fbmod", "") + "_*.archive"))
                            {
                                File.Copy(archiveFi.FullName, Path.Combine(modsDir.FullName, archiveFi.Name));
                            }

                            // add mod to manager
                            fi = new FileInfo(Path.Combine(modsDir.FullName, fi.Name));
                            lastInstalledMod = AddMod(fi.FullName, newFormat ? 1 : 0);
                        }

                        if (collections.Count > 0)
                        {
                            if (filename.Contains(".zip"))
                            {
                                // now actually decompress files
                                ZipDecompressor decompressor = new ZipDecompressor();
                                decompressor.OpenArchive(filename);
                                foreach (CompressedFileInfo compressedFi in decompressor.EnumerateFiles())
                                {
                                    if (collections.Contains(compressedFi.Filename))
                                    {
                                        decompressor.DecompressToFile(Path.Combine(modsDir.FullName, compressedFi.Filename));
                                    }
                                }
                            }
                            else if (filename.Contains(".fbcollection"))
                            {
                                File.Copy(fi.FullName, Path.Combine(modsDir.FullName, fi.Name));
                            }
                        }
                    }
                    catch (FrostyModLoadException e)
                    {
                        errors.Add(new ImportErrorInfo { error = e.Message, filename = fi.Name });
                        File.Delete(fi.FullName);
                    }
                }

                // add collections to the mod manager
                for (int i = 0; i < collections.Count; i++)
                {
                    FileInfo fi = new FileInfo(Path.Combine(modsDir.FullName, collections[i]));
                    lastInstalledMod = AddCollection(fi.FullName, 0);
                }
            });

            ICollectionView view = CollectionViewSource.GetDefaultView(availableModsList.ItemsSource);

            view.Refresh();
            ApplyAvailableModsView();

            if (lastInstalledMod != null)
            {
                // set description to last installed mod
                tabControl.SelectedIndex = 1;
                availableModsList.SelectedItem = lastInstalledMod;
            }

            if (errors.Count > 0)
            {
                // show error window
                InstallErrorsWindow win = new InstallErrorsWindow(errors);
                win.ShowDialog();
            }

            if (packManifest != null)
            {
                if (AddPack(packManifest.name))
                {
                    foreach (string modName in packManifest.mods)
                    {
                        FrostyMod mod = availableMods.Find((IFrostyMod a) =>
                        {
                            return a.Filename.CompareTo(modName) == 0;
                        }) as FrostyMod;

                        if (mod != null)
                            AddModFromUser(mod);
                    }

                    appliedModsList.Items.Refresh();

                    // focus on tab item
                    appliedModsTabItem.IsSelected = true;

                    FrostyMessageBox.Show("Pack has been successfully imported", "Frosty Mod Manager");
                }
            }
        }

        private bool IsCompressed(FileInfo fi) => fi.Extension == ".rar" || fi.Extension == ".zip" || fi.Extension == ".7z" || fi.Extension == ".fbpack";

        private void launchOptionsMenuItem_Click(object sender, RoutedEventArgs e)
        {
            LaunchOptionsWindow win = new LaunchOptionsWindow();
            win.ShowDialog();
        }

        private void aboutMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AboutWindow win = new AboutWindow();
            win.ShowDialog();
        }

        private void modDataMenuItem_Click(object sender, RoutedEventArgs e)
        {
            ManageModDataWindow win = new ManageModDataWindow();
            win.ShowDialog();
        }

        private void appliedModsList_SelectionChanged(object sender, SelectionChangedEventArgs e) => updateAppliedModButtons();

        #region Applied mod reordering helpers

        private const string AppliedModsDragFormat = "FrostyAppliedMods";
        private Point appliedModsDragStart;
        private bool appliedModsDragArmed;

        private FrostyAppliedMod GetAppliedModAtPoint(Point point)
        {
            DependencyObject hit = appliedModsList.InputHitTest(point) as DependencyObject;
            while (hit != null && !(hit is ListBoxItem))
                hit = VisualTreeHelper.GetParent(hit);

            return (hit as ListBoxItem)?.DataContext as FrostyAppliedMod;
        }

        private int GetAppliedModDropIndex(Point point)
        {
            for (int i = 0; i < appliedModsList.Items.Count; i++)
            {
                ListBoxItem container = appliedModsList.ItemContainerGenerator.ContainerFromIndex(i) as ListBoxItem;
                if (container == null)
                    continue;

                Point topLeft = container.TranslatePoint(new Point(0, 0), appliedModsList);
                if (point.Y < topLeft.Y + (container.ActualHeight / 2))
                    return i;
            }

            return appliedModsList.Items.Count;
        }

        private void appliedModsList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // don't let a click on the enable checkbox turn into a drag
            DependencyObject source = e.OriginalSource as DependencyObject;
            if (source != null && source.FindVisualAncestor(d => d is CheckBox) != null)
            {
                appliedModsDragArmed = false;
                return;
            }

            appliedModsDragStart = e.GetPosition(null);
            appliedModsDragArmed = true;
            appliedModsPendingCollapse = null;

            // A plain click on an item that is already part of a multi-selection would normally collapse
            // the selection to that one item before the drag starts, so only that mod got moved.
            // Keep the selection until the mouse is released without dragging.
            FrostyAppliedMod pressed = GetAppliedModAtPoint(e.GetPosition(appliedModsList));
            if (pressed != null &&
                appliedModsList.SelectedItems.Count > 1 &&
                appliedModsList.SelectedItems.Contains(pressed) &&
                (Keyboard.Modifiers & (ModifierKeys.Shift | ModifierKeys.Control)) == ModifierKeys.None)
            {
                appliedModsPendingCollapse = pressed;
                appliedModsList.Focus();
                e.Handled = true;
            }
        }

        private FrostyAppliedMod appliedModsPendingCollapse;

        // Reads the game catalogs and Frosty caches once in the background while the manager is idle,
        // so the first launch finds them already in the operating system's file cache instead of
        // reading them from disk. Skipped on low-memory machines and capped relative to installed RAM.
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct MemoryStatusEx
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx status);

        private static ulong GetTotalPhysicalMemory()
        {
            MemoryStatusEx status = new MemoryStatusEx { dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MemoryStatusEx)) };
            return GlobalMemoryStatusEx(ref status) ? status.ullTotalPhys : 0;
        }

        private void StartFilePrewarm(string gamePath)
        {
            if (string.IsNullOrEmpty(gamePath) || !Directory.Exists(gamePath))
                return;

            Thread thread = new Thread(() =>
            {
                try
                {
                    ulong totalRam = GetTotalPhysicalMemory();
                    long budget = (long)(totalRam / 4); // never pre-read more than a quarter of the RAM
                    if (totalRam < 12UL * 1024 * 1024 * 1024)
                        return;

                    List<string> files = new List<string>();
                    foreach (string sub in new[] { "Data", "Patch" })
                    {
                        string dir = Path.Combine(gamePath, sub);
                        if (Directory.Exists(dir))
                            files.AddRange(Directory.EnumerateFiles(dir, "cas.cat", SearchOption.AllDirectories));
                    }
                    if (Directory.Exists("Caches"))
                        files.AddRange(Directory.EnumerateFiles("Caches"));

                    byte[] buffer = new byte[4 * 1024 * 1024];
                    long read = 0;
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    foreach (string file in files)
                    {
                        FileInfo fi = new FileInfo(file);
                        if (read + fi.Length > budget)
                            continue;

                        using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, buffer.Length, FileOptions.SequentialScan))
                        {
                            while (fs.Read(buffer, 0, buffer.Length) > 0) { }
                        }
                        read += fi.Length;
                    }
                    Dispatcher.BeginInvoke((Action)(() => App.Logger.Log($"Pre-loaded {read / (1024 * 1024)} MB of game data into the file cache in {watch.Elapsed.TotalSeconds:F1}s")));
                }
                catch
                {
                    // purely an optimisation, never an error
                }
            });
            thread.IsBackground = true;
            thread.Priority = ThreadPriority.BelowNormal;
            thread.Start();
        }

        // Keyboard shortcuts for the applied mods list:
        // Shift+Up/Down = 1 place, Ctrl+Shift+Up/Down = 5 places, Ctrl+Alt+Up = top, Ctrl+Alt+Down = bottom
        private void appliedModsList_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if ((key != Key.Up && key != Key.Down) || selectedPack == null || appliedModsList.SelectedItems.Count == 0)
                return;

            ModifierKeys mods = Keyboard.Modifiers;
            bool ctrl = (mods & ModifierKeys.Control) != 0;
            bool shift = (mods & ModifierKeys.Shift) != 0;
            bool alt = (mods & ModifierKeys.Alt) != 0;
            bool up = key == Key.Up;

            int steps = 0;
            bool toEnd = false;
            if (ctrl && alt && !shift) toEnd = true;
            else if (ctrl && shift && !alt) steps = 5;
            else if (shift && !ctrl && !alt) steps = 1;
            else return;

            List<FrostyAppliedMod> selected = appliedModsList.SelectedItems.Cast<FrostyAppliedMod>().ToList();

            selectedPack.BeginUndoGroup();
            try
            {
                if (toEnd)
                {
                    if (up) selectedPack.MoveModsTop(selected);
                    else selectedPack.MoveModsBottom(selected);
                }
                else
                {
                    for (int i = 0; i < steps; i++)
                    {
                        if (up) selectedPack.MoveModsUp(selected);
                        else selectedPack.MoveModsDown(selected);
                    }
                }
            }
            finally
            {
                selectedPack.EndUndoGroup();
            }

            appliedModsList.Items.Refresh();
            appliedModsList.SelectedItems.Clear();
            foreach (FrostyAppliedMod mod in selected)
                appliedModsList.SelectedItems.Add(mod);
            appliedModsList.Focus();
            updateAppliedModButtons();
            e.Handled = true;
        }

        private void appliedModsList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            appliedModsDragArmed = false;
            if (appliedModsPendingCollapse != null)
            {
                FrostyAppliedMod mod = appliedModsPendingCollapse;
                appliedModsPendingCollapse = null;
                appliedModsList.SelectedItem = mod;
            }
        }

        private void ShowDropIndicator(Point point)
        {
            int index = GetAppliedModDropIndex(point);
            double y = 0;
            int count = appliedModsList.Items.Count;
            if (count > 0)
            {
                int containerIndex = Math.Min(index, count - 1);
                ListBoxItem container = appliedModsList.ItemContainerGenerator.ContainerFromIndex(containerIndex) as ListBoxItem;
                if (container != null)
                {
                    Point topLeft = container.TranslatePoint(new Point(0, 0), appliedModsList);
                    y = index >= count ? topLeft.Y + container.ActualHeight : topLeft.Y;
                }
            }

            dropIndicator.Margin = new Thickness(0, Math.Max(0, y - 1), 0, 0);
            dropIndicator.Visibility = Visibility.Visible;
        }

        private void HideDropIndicator() => dropIndicator.Visibility = Visibility.Collapsed;

        private void appliedModsList_DragLeave(object sender, DragEventArgs e) => HideDropIndicator();

        private void undoButton_Click(object sender, RoutedEventArgs e)
        {
            PerformUndo();
        }

        private bool PerformUndo()
        {
            if (selectedPack == null || !selectedPack.UndoLastMove())
                return false;

            appliedModsList.Items.Refresh();
            appliedModsList.SelectedItems.Clear();
            updateAppliedModButtons();
            return true;
        }

        // Ctrl+Z undoes the last mod move from anywhere in the main window.
        // Text boxes keep their own Ctrl+Z, so typing is left alone.
        private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Z || Keyboard.Modifiers != ModifierKeys.Control)
                return;

            if (Keyboard.FocusedElement is TextBox || Keyboard.FocusedElement is PasswordBox)
                return;

            ComboBox comboBox = Keyboard.FocusedElement as ComboBox;
            if (comboBox != null && comboBox.IsEditable)
                return;

            PerformUndo();
            e.Handled = true;
        }

        private void pintButton_Click(object sender, RoutedEventArgs e)
        {
            PintWindow window = new PintWindow { Owner = this };
            window.ShowDialog();
        }

        private void instructionsButton_Click(object sender, RoutedEventArgs e)
        {
            InstructionsWindow window = new InstructionsWindow { Owner = this };
            window.ShowDialog();
        }

        private void appliedModsList_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!appliedModsDragArmed || e.LeftButton != MouseButtonState.Pressed)
                return;

            Point position = e.GetPosition(null);
            if (Math.Abs(position.X - appliedModsDragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(position.Y - appliedModsDragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            FrostyAppliedMod clickedMod = GetAppliedModAtPoint(e.GetPosition(appliedModsList));
            if (clickedMod == null || !appliedModsList.SelectedItems.Contains(clickedMod))
                return;

            List<FrostyAppliedMod> mods = new List<FrostyAppliedMod>();
            foreach (object item in appliedModsList.SelectedItems)
            {
                if (item is FrostyAppliedMod appliedMod)
                    mods.Add(appliedMod);
            }

            if (mods.Count == 0)
                return;

            appliedModsDragArmed = false;
            appliedModsPendingCollapse = null;
            try
            {
                DragDrop.DoDragDrop(appliedModsList, new DataObject(AppliedModsDragFormat, mods), DragDropEffects.Move);
            }
            finally
            {
                HideDropIndicator();
            }
        }

        private void appliedModsList_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            // make sure the context menu actions apply to the mod that was right clicked
            FrostyAppliedMod mod = GetAppliedModAtPoint(e.GetPosition(appliedModsList));
            if (mod != null)
            {
                appliedModsList.SelectedItem = mod;
                updateAppliedModButtons();
            }
        }

        private void appliedModsList_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            // only offer the move actions when the cursor is actually over a mod
            if (GetAppliedModAtPoint(Mouse.GetPosition(appliedModsList)) == null)
                e.Handled = true;
        }

        private void appliedModsList_DragOver(object sender, DragEventArgs e)
        {
            bool ok = e.Data.GetDataPresent(AppliedModsDragFormat);
            e.Effects = ok ? DragDropEffects.Move : DragDropEffects.None;
            if (ok)
                ShowDropIndicator(e.GetPosition(appliedModsList));
            e.Handled = true;
        }

        private void appliedModsList_Drop(object sender, DragEventArgs e)
        {
            HideDropIndicator();
            List<FrostyAppliedMod> mods = e.Data.GetData(AppliedModsDragFormat) as List<FrostyAppliedMod>;
            if (mods == null || mods.Count == 0 || selectedPack == null)
                return;

            int targetIndex = GetAppliedModDropIndex(e.GetPosition(appliedModsList));
            selectedPack.MoveModsToIndex(mods, targetIndex);

            appliedModsList.Items.Refresh();

            foreach (FrostyAppliedMod mod in mods)
                appliedModsList.SelectedItems.Add(mod);

            updateAppliedModButtons();
            e.Handled = true;
        }

        private void MoveSelectedAppliedModTo(int targetIndex)
        {
            FrostyAppliedMod mod = appliedModsList.SelectedItem as FrostyAppliedMod;
            if (mod == null || selectedPack == null)
                return;

            selectedPack.MoveModsToIndex(new List<FrostyAppliedMod> { mod }, targetIndex);
            appliedModsList.Items.Refresh();

            appliedModsList.SelectedItem = mod;
            updateAppliedModButtons();
        }

        private void moveModTopMenuItem_Click(object sender, RoutedEventArgs e) => MoveSelectedAppliedModTo(0);

        private void moveModMiddleMenuItem_Click(object sender, RoutedEventArgs e) => MoveSelectedAppliedModTo(appliedModsList.Items.Count / 2);

        private void moveModBottomMenuItem_Click(object sender, RoutedEventArgs e) => MoveSelectedAppliedModTo(appliedModsList.Items.Count);

        // Returns the [start, end] index range (inclusive) for a dropdown choice, or null for an empty range.
        // 0 = All, 1 = Top Half, 2 = Middle Half (middle 50%), 3 = Bottom Half, 4 = None
        private static Tuple<int, int> GetHalfRange(int choice, int count)
        {
            if (count <= 0)
                return null;

            switch (choice)
            {
                case 0: return Tuple.Create(0, count - 1);
                case 1: return Tuple.Create(0, ((count + 1) / 2) - 1);
                case 2:
                    int start = count / 4;
                    return Tuple.Create(start, Math.Max(start, ((count * 3) / 4) - 1));
                case 3: return Tuple.Create(count / 2, count - 1);
                default: return null;
            }
        }

        // Enabled:X ticks the chosen part of the list and unticks the rest.
        // Disabled:X unticks the chosen part of the list and ticks the rest.
        // This always gives the same result whatever the current state is, so every option works
        // even when all mods are already ticked (or unticked). Enabled:None unticks everything and
        // Disabled:None ticks everything.
        private void ApplyEnabledState(ComboBox box, bool enable)
        {
            if (box.SelectedIndex == -1 || selectedPack == null)
                return;

            int choice = box.SelectedIndex;
            List<FrostyAppliedMod> mods = selectedPack.AppliedMods;

            // None selects an empty range, so the opposite state lands on the whole list
            Tuple<int, int> range = choice == 4 ? null : GetHalfRange(choice, mods.Count);

            for (int i = 0; i < mods.Count; i++)
            {
                bool inRange = range != null && i >= range.Item1 && i <= range.Item2;
                bool value = inRange ? enable : !enable;

                // mods that could not be found cannot be toggled
                if (mods[i].IsFound)
                    mods[i].IsEnabled = value;
            }

            // reset the dropdown so the same option can be picked again
            box.SelectedIndex = -1;

            appliedModsList.Items.Refresh();
            selectedPack.Refresh();
            updateAppliedModButtons();
        }

        private void enabledComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyEnabledState(enabledComboBox, true);

        private void disabledComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyEnabledState(disabledComboBox, false);

        #endregion

        private void madeByButton_Click(object sender, RoutedEventArgs e)
        {
            BrandingWindow window = new BrandingWindow { Owner = this };
            window.ShowDialog();
        }

        private void twitchLinkButton_Click(object sender, RoutedEventArgs e)
        {
            System.Diagnostics.Process.Start("https://www.twitch.tv/Darkness93_TTV");
        }

        private void updateAppliedModButtons()
        {
            undoButton.IsEnabled = selectedPack != null && selectedPack.CanUndo;

            if (appliedModsList.SelectedItem != null)
            {
                removeButton.IsEnabled = true;

                if (orderComboBox.SelectedIndex == 0)
                {
                    upButton.IsEnabled = appliedModsList.SelectedIndex != 0;
                    downButton.IsEnabled = appliedModsList.SelectedIndex != (appliedModsList.Items.Count - 1);
                }
                else if (orderComboBox.SelectedIndex == 1)
                {
                    upButton.IsEnabled = appliedModsList.SelectedIndex != (appliedModsList.Items.Count - 1);
                    downButton.IsEnabled = appliedModsList.SelectedIndex != 0;
                }
            }
            else
            {
                removeButton.IsEnabled = false;
                upButton.IsEnabled = false;
                downButton.IsEnabled = false;
            }
        }

        private void availableModsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (availableModsList.SelectedIndex == -1)
                return;

            IFrostyMod selectedMod = availableModsList.SelectedItem as IFrostyMod;
            AddModFromUser(selectedMod);
            appliedModsList.Items.Refresh();

            // focus on tab item
            appliedModsTabItem.IsSelected = true;
        }

        public List<Control> AllChildren(DependencyObject parent)
        {
            List<Control> children = new List<Control>();
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is Control)
                    children.Add(child as Control);
                children.AddRange(AllChildren(child));
            }
            return children;
        }

        private void addModButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (IFrostyMod mod in availableModsList.SelectedItems)
                AddModFromUser(mod);

            foreach (IFrostyMod item in availableModsList.Items)
            {
                DependencyObject container = availableModsList.ItemContainerGenerator.ContainerFromItem(item);
                ListView collectionModsList = AllChildren(container).OfType<ListView>().ToList().FirstOrDefault(x => x.Name.Equals("collectionModsList"));

                if (collectionModsList != null)
                    foreach (IFrostyMod mod in collectionModsList.SelectedItems)
                        AddModFromUser(mod);
            }

            appliedModsList.Items.Refresh();

            // focus on tab item
            appliedModsTabItem.IsSelected = true;
        }

        private void SelectedProfile_AppliedModsUpdated(object sender, RoutedEventArgs e)
        {
            if (tabControl.SelectedItem == conflictsTabItem)
                UpdateConflicts();

            conflictsTabItem.Visibility = Visibility.Visible;
            undoButton.IsEnabled = selectedPack != null && selectedPack.CanUndo;
        }

        private string lastConflictsSignature;
        private string conflictTimingText = "";
        private readonly System.Collections.Concurrent.ConcurrentDictionary<FrostyMod, ConflictEntry[]> conflictEntryCache = new System.Collections.Concurrent.ConcurrentDictionary<FrostyMod, ConflictEntry[]>();

        private static string ResourceTypeName(ModResourceType type)
        {
            switch (type)
            {
                case ModResourceType.Ebx: return "ebx";
                case ModResourceType.Res: return "res";
                case ModResourceType.Chunk: return "chunk";
                case ModResourceType.Bundle: return "bundle";
                case ModResourceType.Embedded: return "embedded";
                default: return type.ToString().ToLower();
            }
        }

        private static int ConflictHash(string type, string name)
        {
            unchecked { return (type.GetHashCode() * 31) ^ name.GetHashCode(); }
        }

        private void UpdateConflicts()
        {
            bool onlyShowReplacements = (bool)showOnlyReplacementsCheckBox.IsChecked;

            // if nothing relevant changed since the last build of this view, reuse it
            string signature = (selectedPack != null ? selectedPack.Name : "") + "|" + onlyShowReplacements;
            if (selectedPack != null)
            {
                foreach (FrostyAppliedMod am in selectedPack.AppliedMods)
                {
                    if (am.IsFound && am.IsEnabled)
                        signature += "|" + am.Mod.Filename;
                }
            }
            if (signature == lastConflictsSignature && conflictsListView.ItemsSource != null)
            {
                Dispatcher.BeginInvoke((Action)(() => tabControl.SelectedItem = conflictsTabItem));
                return;
            }

            StringBuilder sb = new StringBuilder();
            List<ModResourceInfo> totalResourceList = new List<ModResourceInfo>();

            CancellationTokenSource cancelToken = new CancellationTokenSource();

            bool cancelled = false;
            FrostyTaskWindow.Show("Updating Actions", "", (task) => {
                try
                {
                    System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();

                    // Stage 1 (parallel): read every enabled mod's resources and work out its actions.
                    // Results are cached per mod, so later rebuilds only process mods that are new.
                    List<FrostyMod> flatMods = new List<FrostyMod>();
                    for (int i = 0; i < selectedPack.AppliedMods.Count; i++)
                    {
                        FrostyAppliedMod appliedMod = selectedPack.AppliedMods[i];
                        if (!appliedMod.IsFound || !appliedMod.IsEnabled)
                            continue;

                        if (appliedMod.Mod is FrostyModCollection collection)
                            flatMods.AddRange(collection.Mods);
                        else
                            flatMods.Add(appliedMod.Mod as FrostyMod);
                    }

                    ConflictEntry[][] perMod = new ConflictEntry[flatMods.Count][];
                    ParallelOptions options = new ParallelOptions
                    {
                        CancellationToken = cancelToken.Token,
                        MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount)
                    };

                    try
                    {
                        Parallel.For(0, flatMods.Count, options, (modIndex) =>
                        {
                            FrostyMod mod = flatMods[modIndex];
                            if (mod == null || !mod.NewFormat)
                            {
                                perMod[modIndex] = new ConflictEntry[0];
                                return;
                            }

                            if (conflictEntryCache.TryGetValue(mod, out ConflictEntry[] cached))
                            {
                                perMod[modIndex] = cached;
                                return;
                            }

                            List<ConflictEntry> entries = new List<ConflictEntry>();
                            foreach (BaseModResource resource in mod.Resources)
                            {
                                if (resource.Type == ModResourceType.Embedded)
                                    continue;

                                options.CancellationToken.ThrowIfCancellationRequested();

                                string resType = ResourceTypeName(resource.Type);
                                string resourceName = resource.Name;

                                if (resource.UserData != "")
                                {
                                    string[] arr = resource.UserData.Split(';');
                                    resType = arr[0].ToLower();
                                    resourceName = arr[1];
                                }

                                ModPrimaryActionType primaryAction = ModPrimaryActionType.None;
                                if (resource.HasHandler)
                                {
                                    if ((uint)resource.Handler == 0xBD9BFB65)
                                        primaryAction = ModPrimaryActionType.Merge;
                                    else
                                    {
                                        ICustomActionHandler handler = null;
                                        if (resource.Type == ModResourceType.Ebx)
                                            handler = App.PluginManager.GetCustomHandler((uint)resource.Handler);
                                        else if (resource.Type == ModResourceType.Res)
                                            handler = App.PluginManager.GetCustomHandler((ResourceType)(resource as ResResource).ResType);

                                        if (handler.Usage == HandlerUsage.Merge)
                                        {
                                            foreach (string actionString in handler.GetResourceActions(resource.Name, mod.GetResourceData(resource)))
                                            {
                                                string[] arr = actionString.Split(';');
                                                entries.Add(new ConflictEntry { ResType = arr[1], ResName = arr[0], Action = (ModPrimaryActionType)Enum.Parse(typeof(ModPrimaryActionType), arr[2]), ModName = mod.Filename, Hash = ConflictHash(arr[1], arr[0]) });
                                            }
                                            primaryAction = ModPrimaryActionType.Merge;
                                        }
                                        else primaryAction = ModPrimaryActionType.Modify;
                                    }
                                }
                                else if (resource.IsAdded) primaryAction = ModPrimaryActionType.Add;
                                else if (resource.IsModified) primaryAction = ModPrimaryActionType.Modify;

                                List<int> added = null;
                                if (resource.AddedBundles is List<int> addedList && addedList.Count > 0)
                                    added = addedList;

                                entries.Add(new ConflictEntry { ResType = resType, ResName = resourceName, Action = primaryAction, AddedBundles = added, ModName = mod.Filename, Hash = ConflictHash(resType, resourceName) });
                            }

                            ConflictEntry[] result = entries.ToArray();
                            conflictEntryCache[mod] = result;
                            perMod[modIndex] = result;
                        });
                    }
                    catch (AggregateException ex) when (ex.InnerExceptions.Count > 0 && ex.InnerExceptions.All(x => x is OperationCanceledException))
                    {
                        throw new OperationCanceledException();
                    }

                    long readMs = timer.ElapsedMilliseconds;

                    // Stage 2 (parallel): merge into per-resource infos. Work is split into shards by resource
                    // hash so no locking is needed; each shard still walks the mods in applied order.
                    int shardCount = Math.Max(1, Environment.ProcessorCount);
                    List<ModResourceInfo>[] shardResults = new List<ModResourceInfo>[shardCount];
                    Parallel.For(0, shardCount, options, (shard) =>
                    {
                        Dictionary<(string, string), ModResourceInfo> lookup = new Dictionary<(string, string), ModResourceInfo>();
                        List<ModResourceInfo> shardList = new List<ModResourceInfo>();
                        foreach (ConflictEntry[] entries in perMod)
                        {
                            if (entries == null)
                                continue;

                            for (int e = 0; e < entries.Length; e++)
                            {
                                if ((uint)entries[e].Hash % (uint)shardCount != (uint)shard)
                                    continue;

                                (string, string) key = (entries[e].ResType, entries[e].ResName);
                                if (!lookup.TryGetValue(key, out ModResourceInfo info))
                                {
                                    info = new ModResourceInfo(entries[e].ResName, entries[e].ResType);
                                    lookup.Add(key, info);
                                    shardList.Add(info);
                                }
                                info.AddMod(entries[e].ModName, entries[e].Action, entries[e].AddedBundles);
                            }
                        }
                        shardResults[shard] = shardList;
                    });

                    foreach (List<ModResourceInfo> shardList in shardResults)
                        totalResourceList.AddRange(shardList);

                    long mergeMs = timer.ElapsedMilliseconds - readMs;
                    conflictTimingText = $"read {readMs} ms, merge {mergeMs} ms, {totalResourceList.Count} resources";

                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                }

                if (onlyShowReplacements)
                    totalResourceList.RemoveAll(item => item.ModCount <= 1);
            }, showCancelButton: true, cancelCallback: (task) => cancelToken.Cancel());

            if (cancelled)
            {
                Dispatcher.BeginInvoke((Action)(() => tabControl.SelectedItem = appliedModsTabItem));
                return;
            }

            List<GridViewColumn> columns = new List<GridViewColumn>
            {
                new GridViewColumn
                {
                    Header = "Resource",
                    CellTemplate = conflictsListView.Resources["conflictsNameTemplate"] as DataTemplate
                }
            };

            for (int i = 0; i < selectedPack.AppliedMods.Count; i++)
            {
                FrostyAppliedMod appliedMod = selectedPack.AppliedMods[i];
                if (!appliedMod.IsFound || !appliedMod.IsEnabled)
                    continue;

                Binding primaryActionBinding = new Binding("") { Converter = new ModPrimaryActionConverter(), ConverterParameter = appliedMod.Mod.Filename };
                Binding primaryTooltipBinding = new Binding("") { Converter = new ModPrimaryActionTooltipConverter(), ConverterParameter = appliedMod.Mod.Filename };
                Binding secondaryActionBinding = new Binding("") { Converter = new ModSecondaryActionConverter(), ConverterParameter = appliedMod.Mod.Filename };
                Binding secondaryTooltipBinding = new Binding("") { Converter = new ModSecondaryActionTooltipConverter(), ConverterParameter = appliedMod.Mod.Filename };

                GridViewColumn gvc = new GridViewColumn() { Header = appliedMod.Mod.ModDetails.Title, HeaderTemplate = conflictsListView.Resources["conflictsModHeaderTemplate"] as DataTemplate };
                DataTemplate dt = new DataTemplate(typeof(Grid));

                FrameworkElementFactory factory = new FrameworkElementFactory(typeof(StackPanel));
                factory.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
                factory.SetValue(StackPanel.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                factory.SetValue(Grid.HeightProperty, 22.0d);

                FrameworkElementFactory img = new FrameworkElementFactory(typeof(Image));
                img.SetBinding(Image.SourceProperty, primaryActionBinding);
                img.SetValue(Image.HeightProperty, 18.0d);
                img.SetValue(Image.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                img.SetValue(Image.VerticalAlignmentProperty, VerticalAlignment.Center);
                img.SetValue(Image.OpacityProperty, 0.75d);
                img.SetValue(Image.ToolTipProperty, primaryTooltipBinding);

                FrameworkElementFactory simg = new FrameworkElementFactory(typeof(Image));
                simg.SetBinding(Image.SourceProperty, secondaryActionBinding);
                simg.SetValue(Image.HeightProperty, 18.0d);
                simg.SetValue(Image.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                simg.SetValue(Image.VerticalAlignmentProperty, VerticalAlignment.Center);
                simg.SetValue(Image.OpacityProperty, 0.75d);
                simg.SetValue(Image.ToolTipProperty, secondaryTooltipBinding);

                factory.AppendChild(img);
                factory.AppendChild(simg);

                dt.VisualTree = factory;
                gvc.CellTemplate = dt;
                gvc.Width = 150;

                columns.Add(gvc);
            }

            GridView gv = conflictsListView.View as GridView;

            gv.Columns.Clear();
            foreach (GridViewColumn gvc in columns)
                gv.Columns.Add(gvc);

            System.Diagnostics.Stopwatch uiTimer = System.Diagnostics.Stopwatch.StartNew();
            totalResourceList.Sort((ModResourceInfo a, ModResourceInfo b) =>
            {
                int result = a.Type[1].CompareTo(b.Type[1]);
                return result == 0 ? string.CompareOrdinal(a.Name, b.Name) : result;
            });
            long sortMs = uiTimer.ElapsedMilliseconds;

            lastConflictsSignature = signature;
            App.Logger.Log($"Actions tab: {conflictTimingText}, sort {sortMs} ms, columns/UI {uiTimer.ElapsedMilliseconds - sortMs} ms");
            Dispatcher.BeginInvoke((Action)(() => tabControl.SelectedItem = conflictsTabItem));
            conflictsListView.ItemsSource = totalResourceList;
            conflictsListView.SelectedIndex = 0;
        }

        private void AddResourceAction(List<ModResourceInfo> totalResourceList, string modName, string resourceName, string resourceType, ModPrimaryActionType type)
        {
            int index = totalResourceList.FindIndex((ModResourceInfo a) => a.Equals(resourceType + "/" + resourceName));
            if (index == -1)
            {
                ModResourceInfo resInfo = new ModResourceInfo(resourceName, resourceType);
                totalResourceList.Add(resInfo);
                index = totalResourceList.Count - 1;
            }

            totalResourceList[index].AddMod(modName, type, null);
        }

        private void tabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (conflictsTabItem.IsSelected)
            {
                UpdateConflicts();
            }
        }

        private void launchConfigurationWindow_Click(object sender, RoutedEventArgs e)
        {
            Config.Save();
            //Config.Save(App.configFilename);

            Windows.PrelaunchWindow2 SelectConfiguration = new Windows.PrelaunchWindow2();
            App.Current.MainWindow = SelectConfiguration;
            SelectConfiguration.Show();
            Close();
        }

        private void logTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (tb.IsFocused)
                tb.MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous));
            tb.ScrollToEnd();
        }

        private void availableModsFilter_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                availableModsFilter_LostFocus(this, new RoutedEventArgs());
        }

        private void availableModsFilter_LostFocus(object sender, RoutedEventArgs e)
        {
            ApplyAvailableModsView();
        }

        #region Left panel display mode

        private enum AvailableModsMode
        {
            NotChosen,
            Recent,
            Filtered,
            None
        }

        // chosen again on every start, so it is deliberately not saved
        private AvailableModsMode availableModsMode = AvailableModsMode.NotChosen;
        private int recentModsCount = 10;

        private void AddModFromUser(IFrostyMod mod)
        {
            if (mod == null)
                return;

            selectedPack.AddMod(mod);
            ModAddedLog.Record(mod.Filename);
            if (availableModsMode == AvailableModsMode.Recent)
                ApplyAvailableModsView();
        }

        // mods that were already in a mod list before dates were tracked get the date their file was installed
        private void SeedModAddedDates()
        {
            try
            {
                foreach (FrostyPack pack in packs)
                {
                    foreach (FrostyAppliedMod applied in pack.AppliedMods)
                    {
                        if (!applied.IsFound || applied.Mod == null)
                            continue;

                        string filePath = Path.Combine(modsDir.FullName, applied.Mod.Filename);
                        DateTime when = File.Exists(filePath) ? File.GetCreationTimeUtc(filePath) : DateTime.UtcNow;
                        ModAddedLog.Record(applied.Mod.Filename, when, onlyIfMissing: true);
                    }
                }
            }
            catch
            {
            }
        }

        private void ApplyAvailableModsView()
        {
            if (availableModsList.ItemsSource == null)
                return;

            ListCollectionView view = CollectionViewSource.GetDefaultView(availableModsList.ItemsSource) as ListCollectionView;
            if (view == null)
                return;

            recentOptionsPanel.Visibility = availableModsMode == AvailableModsMode.Recent ? Visibility.Visible : Visibility.Collapsed;
            availableModsFilterTextBox.Visibility = availableModsMode == AvailableModsMode.Filtered ? Visibility.Visible : Visibility.Collapsed;
            availableModsHint.Visibility = (availableModsMode == AvailableModsMode.NotChosen || availableModsMode == AvailableModsMode.None) ? Visibility.Visible : Visibility.Collapsed;
            availableModsHint.Text = availableModsMode == AvailableModsMode.None ? "Mod list hidden. Use the buttons above to show mods." : "Choose how to list your mods using the buttons above.";
            addedDateColumn.Width = availableModsMode == AvailableModsMode.Recent ? 130 : 0;

            showRecentButton.FontWeight = availableModsMode == AvailableModsMode.Recent ? FontWeights.Bold : FontWeights.Normal;
            showFilteredButton.FontWeight = availableModsMode == AvailableModsMode.Filtered ? FontWeights.Bold : FontWeights.Normal;
            showNoneButton.FontWeight = availableModsMode == AvailableModsMode.None ? FontWeights.Bold : FontWeights.Normal;

            using (view.DeferRefresh())
            {
                view.GroupDescriptions.Clear();
                view.CustomSort = null;

                switch (availableModsMode)
                {
                    case AvailableModsMode.Recent:
                        {
                            var recent = availableMods
                                .Select(m => new { Mod = m, Date = ModAddedLog.Get(m) })
                                .Where(x => x.Date.HasValue)
                                .OrderByDescending(x => x.Date.Value)
                                .Take(recentModsCount)
                                .ToList();
                            HashSet<IFrostyMod> shown = new HashSet<IFrostyMod>(recent.Select(x => x.Mod));
                            Dictionary<IFrostyMod, DateTime> dates = recent.ToDictionary(x => x.Mod, x => x.Date.Value);

                            view.Filter = (object o) => shown.Contains((IFrostyMod)o);
                            view.CustomSort = new RecentModComparer(dates);
                            break;
                        }
                    case AvailableModsMode.Filtered:
                        {
                            view.GroupDescriptions.Add(new PropertyGroupDescription("ModDetails.Category", null, StringComparison.OrdinalIgnoreCase));
                            string text = availableModsFilterTextBox.Text;
                            if (string.IsNullOrEmpty(text))
                                view.Filter = null;
                            else
                            {
                                string lower = text.ToLower();
                                view.Filter = (object o) => ((IFrostyMod)o).ModDetails.Title.ToLower().Contains(lower);
                            }
                            break;
                        }
                    default:
                        view.GroupDescriptions.Add(new PropertyGroupDescription("ModDetails.Category", null, StringComparison.OrdinalIgnoreCase));
                        view.Filter = (object o) => false;
                        break;
                }
            }
        }

        private class RecentModComparer : System.Collections.IComparer
        {
            private readonly Dictionary<IFrostyMod, DateTime> dates;
            public RecentModComparer(Dictionary<IFrostyMod, DateTime> d) { dates = d; }

            public int Compare(object x, object y)
            {
                DateTime a = dates.TryGetValue((IFrostyMod)x, out DateTime da) ? da : DateTime.MinValue;
                DateTime b = dates.TryGetValue((IFrostyMod)y, out DateTime db) ? db : DateTime.MinValue;
                return b.CompareTo(a);
            }
        }

        private void showRecentButton_Click(object sender, RoutedEventArgs e)
        {
            availableModsMode = AvailableModsMode.Recent;
            ApplyAvailableModsView();
        }

        private void showFilteredButton_Click(object sender, RoutedEventArgs e)
        {
            availableModsMode = AvailableModsMode.Filtered;
            ApplyAvailableModsView();
        }

        private void showNoneButton_Click(object sender, RoutedEventArgs e)
        {
            availableModsMode = AvailableModsMode.None;
            ApplyAvailableModsView();
        }

        private void recentCountTextBox_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                ApplyRecentCount();
        }

        private void recentCountTextBox_LostFocus(object sender, RoutedEventArgs e) => ApplyRecentCount();

        private void ApplyRecentCount()
        {
            if (!int.TryParse(recentCountTextBox.Text, out int count) || count < 1)
                count = recentModsCount;

            recentModsCount = Math.Min(count, 1000);
            recentCountTextBox.Text = recentModsCount.ToString();
            Config.Add("RecentModsShown", recentModsCount, ConfigScope.Game);
            ApplyAvailableModsView();
        }

        #endregion

        private void PART_ShowOnlyReplacementsCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            UpdateConflicts();
        }

        private void optionsMenuItem_Click(object sender, RoutedEventArgs e)
        {
            OptionsWindow win = new OptionsWindow();
            win.ShowDialog();
        }

        private void ZipPack(string filename)
        {
            FrostyTaskWindow.Show("Exporting Pack", "", (task) =>
            {
                try
                {
                    List<string> mods = new List<string>();
                    foreach (FrostyAppliedMod mod in selectedPack.AppliedMods)
                    {
                        if (mod.IsFound && mod.IsEnabled)
                            mods.Add(mod.Mod.Filename);
                    }

                    PackManifest manifest = new PackManifest()
                    {
                        managerVersion = App.Version,
                        version = manifestVersion,
                        name = selectedPack.Name,
                        mods = mods
                    };

                    using (ZipArchive archive = ZipFile.Open(filename, ZipArchiveMode.Create))
                    {
                        foreach (FrostyAppliedMod mod in selectedPack.AppliedMods)
                        {
                            if (mod.Mod is FrostyModCollection)
                                continue;
                            archive.CreateEntryFromFile((mod.Mod as FrostyMod).Path, mod.Mod.Filename);
                        }

                        ZipArchiveEntry manifestEntry = archive.CreateEntry("manifest.json");
                        using (Stream stream = manifestEntry.Open())
                        {
                            byte[] buffer = Encoding.ASCII.GetBytes(JsonConvert.SerializeObject(manifest, Formatting.Indented));

                            stream.Write(buffer, 0, buffer.Length);
                        }

                        archive.Dispose();
                    }
                }
                catch
                {
                    File.Delete(filename);
                }
            });
        }

        private void packImport_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "*.fbpack;*.zip (Fb Pack) |*.fbpack;*.zip",
                Title = "Import Pack",
                Multiselect = false
            };

            if (ofd.ShowDialog() == true)
            {
                InstallMods(ofd.FileNames);
            }
        }

        private void packExport_Click(object sender, RoutedEventArgs e)
        {
            FrostySaveFileDialog sfd = new FrostySaveFileDialog("Save Pack As", "*.fbpack (FBPack)|*.fbpack", "FBPack");
            if (sfd.ShowDialog())
            {
                if (File.Exists(sfd.FileName))
                    FrostyMessageBox.Show("A file with the same name already exists", "Frosty Mod Manager");
                else
                    ZipPack(sfd.FileName);
            }
        }

        private void importPackButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "*.fbpack;*.zip (Fb Pack) |*.fbpack;*.zip",
                Title = "Import Pack",
                Multiselect = false
            };

            if (ofd.ShowDialog() == true)
            {
                InstallMods(ofd.FileNames);
            }
        }

        private void collectionExport_Click(object sender, RoutedEventArgs e)
        {
            var ew = new Windows.CollectionSettingsWindow(selectedPack.AppliedMods);
            ew.ShowDialog();
        }

        private void collectionModsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            ListView collectionModsList = (ListView)sender;
            if (collectionModsList.SelectedIndex == -1)
                return;

            availableModsList.SelectedIndex = -1;

            IFrostyMod selectedMod = collectionModsList.SelectedItem as IFrostyMod;
            AddModFromUser(selectedMod);
            appliedModsList.Items.Refresh();

            // focus on tab item
            appliedModsTabItem.IsSelected = true;
        }

        private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is ListBox && !e.Handled)
            {
                e.Handled = true;
                var eventArg = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta);
                eventArg.RoutedEvent = UIElement.MouseWheelEvent;
                eventArg.Source = sender;
                var parent = ((Control)sender).Parent as UIElement;
                parent.RaiseEvent(eventArg);
            }
        }

        private void collectionModsList_LostFocus(object sender, RoutedEventArgs e) {
            ((ListView)sender).UnselectAll();
        }

        private void orderComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Setter setter = new Setter(DockPanel.DockProperty, Dock.Top);
            switch (orderComboBox.SelectedIndex)
            {
                case 0:
                    setter = new Setter(DockPanel.DockProperty, Dock.Top);
                    Config.Add("ApplyModOrder", "List");
                    break;
                case 1:
                    setter = new Setter(DockPanel.DockProperty, Dock.Bottom);
                    Config.Add("ApplyModOrder", "Priority");
                    break;
            }
            Style style = new Style(typeof(ListBoxItem), FindResource(typeof(ListBoxItem)) as Style);
            style.Setters.Add(setter);
            appliedModsList.ItemContainerStyle = style;

            updateAppliedModButtons();
        }

        private void CopyFullExceptionMenuItem_Click(object sender, RoutedEventArgs e)
        {
            Plugin selectedPlugin = (Plugin)LoadedPluginsList.SelectedItem;

            // retrieve the selected plugin's load exception, execute ToString on it, and add the result to the clipboard
            Clipboard.SetText(string.Format("[{0}]\n{1}", new string[]
            {
                DateTime.Now.ToString(),
                selectedPlugin.LoadException.ToString()
            }));
        }

        private void LoadMenuExtensions()
        {
            // Add menu extensions to Mod Manager
            foreach (var menuExtension in App.PluginManager.MenuExtensions)
            {
                MenuItem foundMenuItem = null;
                foreach (MenuItem menuItem in menu.Items)
                {
                    // contains top level menu item already
                    if (menuExtension.TopLevelMenuName.Equals(menuItem.Header as string, StringComparison.OrdinalIgnoreCase))
                    {
                        foundMenuItem = menuItem;
                        break;
                    }
                }

                if (foundMenuItem == null)
                {
                    foundMenuItem = new MenuItem() { Header = menuExtension.TopLevelMenuName };

                    // insert the top-level Menu behind the Help Menu
                    menu.Items.Insert(menu.Items.Count - 1, foundMenuItem);
                }

                if (!string.IsNullOrEmpty(menuExtension.SubLevelMenuName))
                {
                    MenuItem parentMenuItem = null;
                    foreach (var menuItem in foundMenuItem.Items)
                    {
                        if (menuItem is MenuItem item)
                        {
                            if (menuExtension.SubLevelMenuName.Equals(item.Header as string, StringComparison.OrdinalIgnoreCase))
                            {
                                parentMenuItem = foundMenuItem;
                                foundMenuItem = item;
                                break;
                            }
                        }
                    }

                    if (parentMenuItem == null)
                    {
                        parentMenuItem = foundMenuItem;
                        foundMenuItem = new MenuItem { Header = menuExtension.SubLevelMenuName };
                        parentMenuItem.Items.Add(foundMenuItem);
                    }
                }

                MenuItem menuExtItem = new MenuItem
                {
                    Header = menuExtension.MenuItemName,
                    Icon = new Image() { Source = menuExtension.Icon },
                    Command = menuExtension.MenuItemClicked
                };
                foundMenuItem.Items.Add(menuExtItem);
            }
        }
    }
}
