using Frosty.Controls;
using Frosty.Core.Sdk;
using Frosty.Core.IO;
using FrostySdk;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;

namespace Frosty.Core.Windows
{
    public enum SdkUpdateTaskState
    {
        Inactive,
        Active,
        CompletedSuccessful,
        CompletedFail
    }

    public class SdkUpdateTask : INotifyPropertyChanged
    {
        public delegate bool TaskDelegate(SdkUpdateTask task, object state);

        public string DisplayName { get => displayName; set { displayName = value; NotifyPropertyChanged(); } }
        public SdkUpdateTaskState State { get => state; set { state = value; NotifyPropertyChanged(); } }
        public string StatusMessage { get => statusMessage; set { statusMessage = value; NotifyPropertyChanged(); } }
        public string FailMessage { get => failMessage; set { failMessage = value; NotifyPropertyChanged(); } }
        public TaskDelegate Task { get; set; }

        private string displayName;
        private SdkUpdateTaskState state;
        private string statusMessage;
        private string failMessage;

        public SdkUpdateTask()
        {
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class SdkUpdateState
    {
        public Process Process;
        public long TypeInfoOffset;
        public ClassesSdkCreator Creator;
    }

    /// <summary>
    /// Interaction logic for SdkUpdateWindow.xaml
    /// </summary>
    public partial class SdkUpdateWindow : FrostyDockableWindow
    {
        public string ProfileName => ProfilesLibrary.DisplayName;
        private SdkUpdateTask failedTask = null;
        private bool appFolderOpened = false;

        public SdkUpdateWindow(Window owner)
        {
            InitializeComponent();
            Owner = owner;
        }

        private async void NextButton_Click(object sender, RoutedEventArgs e)
        {
            pageOne.Visibility = Visibility.Collapsed;
            pageTwo.Visibility = Visibility.Visible;

            // tasks to execute async
            List<SdkUpdateTask> tasks = new List<SdkUpdateTask>()
            {
                new SdkUpdateTask() { DisplayName = "Waiting for process to become active", Task = OnDetectRunningProcess },
                new SdkUpdateTask() { DisplayName = "Scanning for type info offset", Task = OnFindTypeInfoOffset },
                new SdkUpdateTask() { DisplayName = "Dumping types from memory", Task = OnGatherTypesFromMemory },
                new SdkUpdateTask() { DisplayName = "Cross referencing assets", Task = OnCrossReferenceAssets },
                new SdkUpdateTask() { DisplayName = "Creating SDK", Task = OnCreateSdk }
            };
            tasksListBox.ItemsSource = tasks;

            SdkUpdateState state = new SdkUpdateState();

            foreach (var task in tasks)
            {
                // set current task to active and execute
                task.State = SdkUpdateTaskState.Active;
                await Task.Run(() => { task.Task(task, state); });

                if (task.State == SdkUpdateTaskState.CompletedFail)
                {
                    failedTask = task;
                    break;
                }
            }

            // The success text replaces the task list only when the user asks for it,
            // so it can never sit on top of the finished task list.
            successPanel.Visibility = Visibility.Collapsed;
            failMessage.Text = (failedTask != null) ? failedTask.FailMessage : "";

            if (failedTask == null)
            {
                proceedButton.Visibility = Visibility.Visible;
                finishButton.IsEnabled = false;
            }
            else
            {
                proceedButton.Visibility = Visibility.Collapsed;
                finishButton.IsEnabled = true;
            }
        }

        private void ProceedButton_Click(object sender, RoutedEventArgs e)
        {
            tasksPanel.Visibility = Visibility.Collapsed;
            proceedButton.Visibility = Visibility.Collapsed;
            successPanel.Visibility = Visibility.Visible;
            finishButton.IsEnabled = true;
        }

        private void FinishButton_Click(object sender, RoutedEventArgs e)
        {
            if (failedTask == null && !appFolderOpened)
                OpenAppFolder();

            Application.Current.Shutdown();
            DialogResult = true;
            Close();
        }

        private void OpenFolderLink_Click(object sender, RoutedEventArgs e)
        {
            OpenAppFolder();
        }

        /// <summary>
        /// Opens the folder the app was started from so the manager can be started again by
        /// double clicking its executable. Nothing is launched from here, so no second
        /// process interferes with this one.
        /// </summary>
        private void OpenAppFolder()
        {
            try
            {
                string folder = GetAppFolder();
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                    return;

                Process.Start(new ProcessStartInfo
                {
                    FileName = folder,
                    UseShellExecute = true
                });
                appFolderOpened = true;
            }
            catch
            {
                // opening the folder is best effort
            }
        }

        /// <summary>
        /// The folder the app was launched from when it still holds the executable,
        /// otherwise the folder the executable lives in.
        /// </summary>
        private static string GetAppFolder()
        {
            string exePath = null;
            try
            {
                exePath = Process.GetCurrentProcess().MainModule?.FileName;
            }
            catch
            {
                // fall through to the entry assembly below
            }

            if (string.IsNullOrEmpty(exePath))
                exePath = System.Reflection.Assembly.GetEntryAssembly()?.Location;

            string workingDirectory = Environment.CurrentDirectory;

            if (!string.IsNullOrEmpty(exePath))
            {
                string exeFolder = Path.GetDirectoryName(exePath);
                if (!string.IsNullOrEmpty(workingDirectory) && Directory.Exists(workingDirectory)
                    && File.Exists(Path.Combine(workingDirectory, Path.GetFileName(exePath))))
                    return workingDirectory;

                if (!string.IsNullOrEmpty(exeFolder) && Directory.Exists(exeFolder))
                    return exeFolder;
            }

            return workingDirectory;
        }

        /// <summary>
        /// Waits for the game process to become active before completing
        /// </summary>
        private bool OnDetectRunningProcess(SdkUpdateTask task, object state)
        {
            Process foundProcess = null;
            SdkUpdateState updateState = state as SdkUpdateState;

            while (true)
            {
                foreach (var process in Process.GetProcesses())
                {
                    try
                    {
                        string processFilename = process.MainModule?.ModuleName;
                        if (string.IsNullOrEmpty(processFilename))
                            continue;

                        FileInfo fi = new FileInfo(processFilename);
                        if (fi.Name.IndexOf(ProfilesLibrary.ProfileName, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            foundProcess = process;
                            break;
                        }
                    }
                    catch (Exception)
                    {
                        if (process.ProcessName.IndexOf(ProfilesLibrary.ProfileName, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            task.FailMessage = string.Format("Unable to access the specified process");
                            task.StatusMessage = process.ProcessName;
                            task.State = SdkUpdateTaskState.CompletedFail;
                            return false;
                        }
                    }
                }

                if (foundProcess != null)
                {
                    while (foundProcess.MainWindowHandle == IntPtr.Zero)
                        System.Threading.Thread.Sleep(TimeSpan.FromSeconds(1));

                    updateState.Process = foundProcess;
                    task.StatusMessage = foundProcess.ProcessName;
                    break;
                }
            }

            task.State = SdkUpdateTaskState.CompletedSuccessful;
            return true;
        }

        /// <summary>
        /// Locates the offset to the first type info object in the active games memory
        /// </summary>
        private bool OnFindTypeInfoOffset(SdkUpdateTask task, object state)
        {
            SdkUpdateState updateState = state as SdkUpdateState;
            long startAddress = updateState.Process.MainModule.BaseAddress.ToInt64();

            MemoryReader reader = new MemoryReader(updateState.Process, startAddress);
            if (reader == null)
            {
                task.State = SdkUpdateTaskState.CompletedFail;
                return false;
            }

            string[] patterns = new string[]
            {
                "488b05???????? 48894108 48890d???????? 48???? C3",
                "488b05???????? 48894108 48890d????????",
                "488b05???????? 488905???????? 488d05???????? 488905???????? E9"
            };

            IList<long> offsets = null;
            foreach (var pattern in patterns)
            {
                reader.Position = startAddress;
                offsets = reader.scan(pattern);
                if (offsets.Count != 0)
                    break;
            }

            if (offsets.Count == 0)
            {
                task.State = SdkUpdateTaskState.CompletedFail;
                task.FailMessage = "Unable to find the first type info offset";
                return false;
            }

            reader.Position = offsets[0] + 3;
            int newValue = reader.ReadInt();
            reader.Position = offsets[0] + 3 + newValue + 4;
            updateState.TypeInfoOffset = reader.ReadLong();

            task.State = SdkUpdateTaskState.CompletedSuccessful;
            task.StatusMessage = string.Format("0x{0}", updateState.TypeInfoOffset.ToString("X8"));
            return true;
        }

        /// <summary>
        /// Gathers all type info objects from the active games memory
        /// </summary>
        private bool OnGatherTypesFromMemory(SdkUpdateTask task, object state)
        {
            SdkUpdateState updateState = state as SdkUpdateState;

            updateState.Creator = new ClassesSdkCreator(updateState);
            bool retCode = updateState.Creator.GatherTypeInfos(task);

            task.State = retCode ? SdkUpdateTaskState.CompletedSuccessful : SdkUpdateTaskState.CompletedFail;
            return retCode;
        }

        /// <summary>
        /// Uses the games assets to determine the final set of classes for the SDK
        /// </summary>
        private bool OnCrossReferenceAssets(SdkUpdateTask task, object state)
        {
            SdkUpdateState updateState = state as SdkUpdateState;
            bool retCode = updateState.Creator.CrossReferenceAssets(task);

            task.State = (retCode) ? SdkUpdateTaskState.CompletedSuccessful : SdkUpdateTaskState.CompletedFail;
            return retCode;
        }

        /// <summary>
        /// Produces the final Profile SDK DLL
        /// </summary>
        private bool OnCreateSdk(SdkUpdateTask task, object state)
        {
            SdkUpdateState updateState = state as SdkUpdateState;
            bool retCode = updateState.Creator.CreateSDK();

            task.State = (retCode) ? SdkUpdateTaskState.CompletedSuccessful : SdkUpdateTaskState.CompletedFail;
            return retCode;
        }
    }
}
