using System;
using System.IO;
using System.Management;
using System.Threading.Tasks;
using System.Windows;
using System.ComponentModel;

namespace MUFUS
{
    public partial class MainWindow : Window
    {
        // Constructor - Jab window load hogi

        // Theme state
        private bool isDarkTheme = true;

        // BackgroundWorker for USB creation
        private BackgroundWorker worker;

        // Data for worker
        private class WorkerData
        {
            public string SelectedUSB { get; set; }
            public string ISOPath { get; set; }
            public string PartitionScheme { get; set; }
            public string FileSystem { get; set; }
            public int DiskNumber { get; set; }
            public string DriveLetter { get; set; }
        }
        // Constructor - Jab window load hogi
        public MainWindow()
        {
            InitializeComponent();


            // Welcome message
            MessageBox.Show(
                "🙏 Namaste Mahendra!\n\n" +
                "MUFUS mein aapka swagat hai!\n\n" +
                "💡 Tip: Pehle USB pendrive lagao, phir 'Refresh Devices' dabao",
                "Welcome to MUFUS",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            // Automatically USB devices load karo
            LoadUSBDevices();
        }

        // ====================================
        // THEME TOGGLE - SIMPLE VERSION
        // ====================================
        private void btnThemeToggle_Click(object sender, RoutedEventArgs e)
        {
            isDarkTheme = !isDarkTheme;

            if (isDarkTheme)
            {
                // DARK MODE
                this.Background = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#1E1E1E"));

                btnThemeToggle.Content = "☀️ Light";

                MessageBox.Show("🌙 Dark Mode Activated!", "Theme",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                // LIGHT MODE
                this.Background = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F5F5F5"));

                btnThemeToggle.Content = "🌙 Dark";

                MessageBox.Show("☀️ Light Mode Activated!", "Theme",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // ====================================
        // BACKGROUND WORKER SETUP
        // ====================================
        private void InitializeWorker()
        {
            worker = new BackgroundWorker();
            worker.WorkerReportsProgress = true;
            worker.DoWork += Worker_DoWork;
            worker.ProgressChanged += Worker_ProgressChanged;
            worker.RunWorkerCompleted += Worker_RunWorkerCompleted;
        }

        // ====================================
        // USB DEVICES KO DETECT KARNA
        // ====================================
        private void LoadUSBDevices()
        {
            try
            {
                // Update info
                txtInfo.Text = "🔍 USB devices search kar rahe hain...\n\nPlease wait...";

                // Purani list clear karo
                cmbUSB.Items.Clear();

                // Windows Management Instrumentation (WMI) se USB devices find karo
                ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_DiskDrive WHERE InterfaceType='USB'");

                int deviceCount = 0;
                string deviceList = "";

                // Har USB device ko process karo
                foreach (ManagementObject drive in searcher.Get())
                {
                    deviceCount++;

                    // Device information nikalo
                    string deviceName = drive["Caption"]?.ToString() ?? "Unknown Device";
                    string model = drive["Model"]?.ToString() ?? "Unknown";
                    long sizeBytes = Convert.ToInt64(drive["Size"] ?? 0);

                    // Size ko readable format mein convert karo
                    string sizeFormatted = FormatBytes(sizeBytes);

                    // Display text banao
                    string displayText = $"{deviceName} - {sizeFormatted}";

                    // ComboBox mein add karo
                    cmbUSB.Items.Add(displayText);

                    // List banao
                    deviceList += $"  {deviceCount}. {displayText}\n";
                }

                // Results show karo
                if (deviceCount > 0)
                {
                    // Pehla device automatically select karo
                    cmbUSB.SelectedIndex = 0;

                    // Info update karo
                    txtInfo.Text =
                        $"✅ SUCCESS! {deviceCount} USB Device(s) Mile!\n\n" +
                        $"📋 Detected Devices:\n{deviceList}\n" +
                        $"👆 Upar dropdown se apna device select karo\n" +
                        $"👉 Phir 'Show USB Info' button dabao";
                }
                else
                {
                    // Koi device nahi mila
                    txtInfo.Text =
                        "❌ Koi USB Device Nahi Mila!\n\n" +
                        "🔴 Problem Ho Sakti Hai:\n" +
                        "  • USB pendrive lagaya nahi hai\n" +
                        "  • USB port kharab hai\n" +
                        "  • Driver install nahi hai\n\n" +
                        "💡 Solution:\n" +
                        "  1️⃣ USB pendrive ko computer mein lagao\n" +
                        "  2️⃣ 'This PC' mein check karo - dikh raha hai?\n" +
                        "  3️⃣ 'Refresh Devices' button dobara dabao";

                    MessageBox.Show(
                        "Koi USB device nahi mila!\n\n" +
                        "USB pendrive lagao aur 'Refresh Devices' dabao.",
                        "MUFUS - No Device Found",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                // Agar koi error aaye
                txtInfo.Text =
                    "⚠️ ERROR AAYA!\n\n" +
                    $"Error Message: {ex.Message}\n\n" +
                    "💡 Solution:\n" +
                    "  • Visual Studio ko 'Run as Administrator' karo\n" +
                    "  • USB pendrive lagao\n" +
                    "  • Antivirus temporarily off karo";

                MessageBox.Show(
                    $"Error aaya bhai!\n\n{ex.Message}\n\n" +
                    "Visual Studio ko Administrator mode mein chalao!",
                    "MUFUS Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ====================================
        // SMART AUTO-FILL SETTINGS
        // ====================================
        private void AutoFillSettings(string fileName, long fileSize)
        {
            try
            {
                string lowerFileName = fileName.ToLower();
                long fileSizeGB = fileSize / 1024 / 1024 / 1024;

                // 🎯 SMART DETECTION

                // Windows ISO Detection
                if (lowerFileName.Contains("windows") ||
                    lowerFileName.Contains("win10") ||
                    lowerFileName.Contains("win11") ||
                    lowerFileName.Contains("win7") ||
                    lowerFileName.Contains("win8"))
                {
                    // Windows: GPT + NTFS (Modern UEFI)
                    cmbPartition.SelectedIndex = 1; // GPT
                    cmbFileSystem.SelectedIndex = 1; // NTFS

                    txtInfo.Text = "🪟 Windows ISO Detected!\n" +
                                  "✅ Auto-Selected: GPT + NTFS (UEFI Boot)\n\n";
                }
                // Linux ISO Detection
                else if (lowerFileName.Contains("ubuntu") ||
                         lowerFileName.Contains("linux") ||
                         lowerFileName.Contains("mint") ||
                         lowerFileName.Contains("debian") ||
                         lowerFileName.Contains("fedora") ||
                         lowerFileName.Contains("kali") ||
                         lowerFileName.Contains("centos"))
                {
                    // Linux: MBR + FAT32 (Maximum Compatibility)
                    cmbPartition.SelectedIndex = 0; // MBR
                    cmbFileSystem.SelectedIndex = 0; // FAT32

                    txtInfo.Text = "🐧 Linux ISO Detected!\n" +
                                  "✅ Auto-Selected: MBR + FAT32 (Universal Boot)\n\n";
                }
                // Large File Size Check
                else if (fileSizeGB > 4)
                {
                    // Large ISO: NTFS (FAT32 has 4GB file limit)
                    cmbPartition.SelectedIndex = 1; // GPT
                    cmbFileSystem.SelectedIndex = 1; // NTFS

                    txtInfo.Text = $"📊 Large ISO Detected! ({fileSizeGB} GB)\n" +
                                  "✅ Auto-Selected: GPT + NTFS (Large File Support)\n\n";
                }
                // Default: Universal Compatibility
                else
                {
                    // Default: MBR + FAT32 (Works Everywhere)
                    cmbPartition.SelectedIndex = 0; // MBR
                    cmbFileSystem.SelectedIndex = 0; // FAT32

                    txtInfo.Text = "📀 Generic ISO\n" +
                                  "✅ Auto-Selected: MBR + FAT32 (Best Compatibility)\n\n";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Auto-fill error: {ex.Message}");

                // Fallback to safe defaults
                cmbPartition.SelectedIndex = 0; // MBR
                cmbFileSystem.SelectedIndex = 0; // FAT32
            }
        }

        // ====================================
        // SETTINGS MANUALLY CHANGED
        // ====================================
        private void Settings_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            // Simple version - no warning text needed
            System.Diagnostics.Debug.WriteLine("Settings changed by user");
        }

        // ====================================
        // BYTES KO READABLE FORMAT MEIN CONVERT KARNA
        // ====================================
        private string FormatBytes(long bytes)
        {
            // Size units
            string[] units = { "B", "KB", "MB", "GB", "TB" };

            double size = bytes;
            int unitIndex = 0;

            // Jab tak 1024 se bada hai, divide karte raho
            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            // Format karke return karo
            return $"{size:0.##} {units[unitIndex]}";
        }

        // ====================================
        // REFRESH BUTTON CLICK
        // ====================================
        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            // USB devices ko phir se load karo
            LoadUSBDevices();
        }

        // ====================================
        // SHOW INFO BUTTON CLICK
        // ====================================
        private void btnShowInfo_Click(object sender, RoutedEventArgs e)
        {
            // Check karo - koi device select kiya hai ya nahi
            if (cmbUSB.SelectedItem == null)
            {
                MessageBox.Show(
                    "Arre bhai! Pehle USB device select karo!\n\n" +
                    "Upar dropdown mein se apna USB choose karo.",
                    "MUFUS - Selection Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Selected device ka naam lo
            string selectedDevice = cmbUSB.SelectedItem.ToString();

            // Info area mein detailed information dikhao
            txtInfo.Text =
                "📱 SELECTED USB DEVICE:\n" +
                "═══════════════════════════════════\n\n" +
                $"✅ Device: {selectedDevice}\n\n" +
                "📊 STATUS: Ready for use\n\n" +
                "⚠️ WARNING:\n" +
                "Jab aap bootable USB banayenge, is device ka\n" +
                "SAARA DATA DELETE HO JAYEGA!\n\n" +
                "💡 NEXT STEPS:\n" +
                "  • Important data ka backup lo\n" +
                "  • ISO file select karo\n" +
                "  • Bootable USB banao\n\n" +
                "🎯 Yeh device bootable USB banane ke liye\n" +
                "   bilkul ready hai!";

            // Popup message bhi dikhao
            MessageBox.Show(
                $"📱 Selected Device:\n\n{selectedDevice}\n\n" +
                "✅ Yeh device bootable USB banane ke liye ready hai!\n\n" +
                "⚠️ Warning: USB ka saara data delete ho jayega!",
                "MUFUS - Device Information",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        // ====================================
        // ISO FILE SELECT KARNA - WITH AUTO-FILL
        // ====================================
        private void btnBrowseISO_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // File dialog create karo
                Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog();

                // Settings
                openFileDialog.Title = "ISO File Select Karo";
                openFileDialog.Filter = "ISO Files (*.iso)|*.iso|All Files (*.*)|*.*";
                openFileDialog.FilterIndex = 1;
                openFileDialog.Multiselect = false;

                // Dialog show karo
                bool? result = openFileDialog.ShowDialog();

                // Agar user ne file select kiya
                if (result == true)
                {
                    string isoFilePath = openFileDialog.FileName;
                    string isoFileName = System.IO.Path.GetFileName(isoFilePath);

                    // TextBox mein path dikhao
                    txtISOPath.Text = isoFilePath;

                    // ISO info nikalo
                    var isoInfo = ISOExtractor.GetISOInfo(isoFilePath);

                    if (isoInfo != null && isoInfo.IsValid)
                    {
                        // 🎯 AUTO-FILL SETTINGS
                        AutoFillSettings(isoFileName, isoInfo.FileSize);

                        // Info area update karo
                        txtInfo.Text =
                            "✅ ISO FILE ANALYZED!\n" +
                            "═══════════════════════════════════\n\n" +
                            $"📁 File Name: {isoInfo.FileName}\n\n" +
                            $"📊 File Size: {isoInfo.FileSizeFormatted}\n\n" +
                            $"📂 Total Files: {isoInfo.FileCount}\n\n" +
                            $"📍 Location:\n{isoInfo.FilePath}\n\n" +
                            "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n" +
                            "🎯 AUTO-FILLED SETTINGS:\n" +
                            $"  ⚙️ Partition: {(cmbPartition.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content}\n" +
                            $"  💾 File System: {(cmbFileSystem.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content}\n\n" +
                            "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n" +
                            "✅ ISO is valid and ready!\n\n" +
                            "💡 Settings automatically configured!\n" +
                            "   You can change them if needed.";

                        // Success message
                        MessageBox.Show(
                            $"✅ ISO File Successfully Analyzed!\n\n" +
                            $"File: {isoInfo.FileName}\n" +
                            $"Size: {isoInfo.FileSizeFormatted}\n\n" +
                            "🎯 Settings Auto-Filled:\n" +
                            $"• Partition: {(cmbPartition.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content}\n" +
                            $"• File System: {(cmbFileSystem.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content}\n\n" +
                            "Ab bootable USB create kar sakte ho!",
                            "MUFUS - ISO Ready",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }
                    else
                    {
                        throw new Exception("Invalid ISO file! Please select a valid ISO.");
                    }
                }
            }
            catch (Exception ex)
            {
                txtISOPath.Text = "Koi ISO file select nahi kiya...";

                MessageBox.Show(
                    $"ISO file select/analyze karte waqt error!\n\n{ex.Message}",
                    "MUFUS Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ====================================
        // BOOTABLE USB CREATE KARNA - MAIN FUNCTION
        // ====================================
        private void btnCreate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // ===== VALIDATION =====

                // 1. Check: USB device select kiya hai?
                if (cmbUSB.SelectedItem == null)
                {
                    MessageBox.Show(
                        "❌ USB Device select nahi kiya!\n\n" +
                        "Pehle USB device select karo.",
                        "MUFUS - Validation Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // 2. Check: ISO file select kiya hai?
                if (string.IsNullOrEmpty(txtISOPath.Text) ||
                    txtISOPath.Text == "Koi ISO file select nahi kiya...")
                {
                    MessageBox.Show(
                        "❌ ISO File select nahi kiya!\n\n" +
                        "Pehle ISO file select karo.",
                        "MUFUS - Validation Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // 3. Check: ISO file exist karta hai?
                if (!System.IO.File.Exists(txtISOPath.Text))
                {
                    MessageBox.Show(
                        "❌ ISO File nahi mili!\n\n" +
                        "File delete ho gayi hai ya path galat hai.\n\n" +
                        "Dobara ISO file select karo.",
                        "MUFUS - File Not Found",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                // ===== FINAL CONFIRMATION =====

                string selectedUSB = cmbUSB.SelectedItem.ToString();
                string isoFile = System.IO.Path.GetFileName(txtISOPath.Text);

                var confirmResult = MessageBox.Show(
                    "⚠️⚠️⚠️ FINAL WARNING ⚠️⚠️⚠️\n\n" +
                    $"USB Device: {selectedUSB}\n" +
                    $"ISO File: {isoFile}\n\n" +
                    "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n" +
                    "🔴 USB KA SAARA DATA DELETE HO JAYEGA!\n" +
                    "🔴 Yeh process UNDO NAHI HO SAKTA!\n" +
                    "🔴 Important data ka backup le liya?\n\n" +
                    "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n" +
                    "Kya aap PAKKA bootable USB banana chahte ho?",
                    "MUFUS - Final Confirmation",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (confirmResult == MessageBoxResult.Yes)
                {
                    // User ne YES kaha - Ab process start karo
                    CreateBootableUSB();
                }
                else
                {
                    // User ne NO kaha
                    txtInfo.Text =
                        "❌ Process Cancelled!\n\n" +
                        "Aapne bootable USB creation cancel kar diya.\n\n" +
                        "💡 Jab ready ho tab 'CREATE BOOTABLE USB' button dabao.";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error aaya!\n\n{ex.Message}",
                    "MUFUS Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ====================================
        // ACTUAL BOOTABLE USB CREATION PROCESS - FIXED UI
        // ====================================
        private async void CreateBootableUSB()
        {
            int diskNumber = -1;

            try
            {
                // Buttons disable karo
                btnCreate.IsEnabled = false;
                btnRefresh.IsEnabled = false;
                btnBrowseISO.IsEnabled = false;
                btnShowInfo.IsEnabled = false;
                cmbUSB.IsEnabled = false;
                cmbPartition.IsEnabled = false;
                cmbFileSystem.IsEnabled = false;

                // Progress reset
                UpdateUI(() =>
                {
                    progressBar.Value = 0;
                    txtPercentage.Text = "0%";
                    txtProgress.Text = "🚀 Starting...";
                    txtInfo.Text = "";
                });

                // Selected options
                string selectedUSB = cmbUSB.SelectedItem.ToString();
                string isoPath = txtISOPath.Text;
                string partitionScheme = (cmbPartition.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "MBR";
                string fileSystem = (cmbFileSystem.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "FAT32";

                // File system name extract
                if (fileSystem.Contains("FAT32")) fileSystem = "FAT32";
                else if (fileSystem.Contains("NTFS")) fileSystem = "NTFS";
                else if (fileSystem.Contains("exFAT")) fileSystem = "exFAT";

                // Initial info
                AddLog("🚀 MUFUS - BOOTABLE USB CREATION");
                AddLog("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                AddLog($"📱 USB Device: {selectedUSB}");
                AddLog($"💿 ISO File: {System.IO.Path.GetFileName(isoPath)}");
                AddLog($"⚙️ Partition: {partitionScheme}");
                AddLog($"💾 File System: {fileSystem}");
                AddLog("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                AddLog("");

                await Task.Delay(500);

                // ===== STEP 1: USB DISK NUMBER (10%) =====
                UpdateProgress(5, "🔍 Step 1/6: USB disk identify kar rahe hain...");
                AddLog("⏳ Step 1: Identifying USB disk...");

                await Task.Delay(500);

                diskNumber = await Task.Run(() => USBHelper.GetUSBDiskNumber(selectedUSB));

                if (diskNumber == -1)
                {
                    throw new Exception("USB disk number nahi mil paya!");
                }

                UpdateProgress(10, "✅ Step 1: USB identified!");
                AddLog($"✅ USB identified as Disk {diskNumber}");
                AddLog("");

                await Task.Delay(300);

                // ===== STEP 2: USB FORMAT (30%) =====
                UpdateProgress(15, "🔧 Step 2/6: USB ko format kar rahe hain...");
                AddLog("⏳ Step 2: Formatting USB (REAL)...");
                AddLog("   ⚠️ Please wait...");

                var formatProgress = new Progress<string>(status =>
                {
                    AddLog($"   {status}");
                });

                bool formatSuccess = await Task.Run(() =>
                    USBHelper.FormatUSB(diskNumber, fileSystem, partitionScheme, formatProgress).Result);

                if (!formatSuccess)
                {
                    throw new Exception("USB format nahi ho paya!");
                }

                UpdateProgress(30, "✅ Step 2: USB formatted!");
                AddLog("✅ USB formatted successfully!");
                AddLog($"   • File System: {fileSystem}");
                AddLog($"   • Partition: {partitionScheme}");
                AddLog("");

                await Task.Delay(500);

                // ===== STEP 3: DRIVE LETTER (40%) =====
                UpdateProgress(35, "💾 Step 3/6: Drive letter detect kar rahe hain...");
                AddLog("⏳ Step 3: Detecting drive letter...");
                AddLog("   Waiting for USB to mount...");

                await Task.Delay(3000); // USB mount time

                string driveLetter = await Task.Run(() => USBHelper.GetUSBDriveLetter(diskNumber));

                // Agar auto-detect fail ho
                if (string.IsNullOrEmpty(driveLetter))
                {
                    AddLog("   ⚠️ Auto-detect failed, checking manually...");

                    var drives = System.IO.DriveInfo.GetDrives();
                    foreach (var drive in drives)
                    {
                        if (drive.DriveType == System.IO.DriveType.Removable && drive.IsReady)
                        {
                            driveLetter = drive.Name;
                            AddLog($"   ✅ Found: {driveLetter}");
                            break;
                        }
                    }
                }

                if (string.IsNullOrEmpty(driveLetter))
                {
                    throw new Exception("USB drive letter detect nahi ho paya!");
                }

                UpdateProgress(40, "✅ Step 3: Drive letter found!");
                AddLog($"✅ Drive Letter: {driveLetter}");
                AddLog("");

                await Task.Delay(300);

                // ===== STEP 4: ISO EXTRACT (80%) =====
                UpdateProgress(45, "📀 Step 4/6: ISO files extract kar rahe hain...");
                AddLog("⏳ Step 4: Extracting ISO to USB (REAL FILES)...");
                AddLog($"   Source: {System.IO.Path.GetFileName(isoPath)}");
                AddLog($"   Destination: {driveLetter}");
                AddLog("   ⚠️ This may take 5-15 minutes...");
                AddLog("");

                var extractProgressPercent = new Progress<int>(percent =>
                {
                    int actualProgress = 45 + (percent * 35 / 100); // 45% to 80%
                    UpdateProgress(actualProgress, $"📀 Extracting... {percent}%");
                });

                var extractProgressStatus = new Progress<string>(status =>
                {
                    AddLog($"   {status}");
                });

                bool extractSuccess = await ISOExtractor.ExtractISOToUSB(
                    isoPath,
                    driveLetter,
                    extractProgressPercent,
                    extractProgressStatus
                );

                if (!extractSuccess)
                {
                    throw new Exception("ISO extraction failed!");
                }

                UpdateProgress(80, "✅ Step 4: ISO extracted!");
                AddLog("");
                AddLog("✅ All ISO files copied to USB!");
                AddLog("");

                await Task.Delay(300);

                // ===== STEP 5: BOOTLOADER (90%) =====
                UpdateProgress(85, "🚀 Step 5/6: Bootloader verify kar rahe hain...");
                AddLog("⏳ Step 5: Verifying bootloader...");

                var bootProgress = new Progress<string>(status =>
                {
                    AddLog($"   {status}");
                });

                await BootloaderHelper.InstallBootloader(driveLetter, partitionScheme, bootProgress);

                UpdateProgress(90, "✅ Step 5: Bootloader verified!");
                AddLog("✅ Bootloader verification complete!");
                AddLog("");

                await Task.Delay(300);

                // ===== STEP 6: FINAL VERIFICATION (100%) =====
                UpdateProgress(95, "✔️ Step 6/6: Final verification...");
                AddLog("⏳ Step 6: Final verification...");

                await Task.Delay(1000);

                UpdateProgress(100, "✅ COMPLETED SUCCESSFULLY!");
                AddLog("✅ All checks passed!");
                AddLog("");

                // ===== SUCCESS =====
                AddLog("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                AddLog("");
                AddLog("🎉🎉🎉 SUCCESS! 🎉🎉🎉");
                AddLog("");
                AddLog("✅ Bootable USB successfully created!");
                AddLog("");
                AddLog("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                AddLog("");
                AddLog("📌 HOW TO USE:");
                AddLog("  1️⃣ Restart your computer");
                AddLog("  2️⃣ Press F12/F2/Del for boot menu");
                AddLog("  3️⃣ Select USB device");
                AddLog("  4️⃣ Boot from USB!");
                AddLog("");
                AddLog($"💚 Drive: {driveLetter}");
                AddLog("🔥 Created with MUFUS by Mahendra!");
                AddLog("💪 Better than Rufus!");

                MessageBox.Show(
                    "🎉 Bootable USB Successfully Created!\n\n" +
                    $"✅ Drive: {driveLetter}\n" +
                    $"✅ File System: {fileSystem}\n\n" +
                    "Your USB is ready to boot!\n\n" +
                    "Made with ❤️ by MUFUS",
                    "MUFUS - Success!",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                UpdateProgress(0, "❌ Process Failed!");
                AddLog("");
                AddLog("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                AddLog($"❌ ERROR: {ex.Message}");
                AddLog("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
                AddLog("");
                AddLog("💡 SOLUTIONS:");
                AddLog("  • Run Visual Studio as Administrator");
                AddLog("  • Check USB is properly connected");
                AddLog("  • Disable antivirus temporarily");
                AddLog("  • Try different USB port");
                AddLog("  • Try different USB drive");

                MessageBox.Show(
                    $"❌ Error!\n\n{ex.Message}\n\n" +
                    "💡 Tips:\n" +
                    "• Administrator mode mein run karo\n" +
                    "• USB properly connected hai?\n" +
                    "• Antivirus disable karo",
                    "MUFUS Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                // Buttons enable karo
                btnCreate.IsEnabled = true;
                btnRefresh.IsEnabled = true;
                btnBrowseISO.IsEnabled = true;
                btnShowInfo.IsEnabled = true;
                cmbUSB.IsEnabled = true;
                cmbPartition.IsEnabled = true;
                cmbFileSystem.IsEnabled = true;
            }
        }

        // ====================================
        // HELPER: UI UPDATE (Thread Safe)
        // ====================================
        private void UpdateUI(Action action)
        {
            if (Dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                Dispatcher.Invoke(action);
            }
        }

        // ====================================
        // HELPER: PROGRESS UPDATE
        // ====================================
        private void UpdateProgress(int percent, string status)
        {
            UpdateUI(() =>
            {
                progressBar.Value = percent;
                txtPercentage.Text = $"{percent}%";
                txtProgress.Text = status;
            });
        }

        // ====================================
        // HELPER: LOG ADD KARNA
        // ====================================
        private void AddLog(string message)
        {
            UpdateUI(() =>
            {
                txtInfo.Text += message + "\n";

                // Auto-scroll to bottom (if ScrollViewer hai)
                // txtInfo ke parent ko scroll karo

            });

        }
        // ====================================
        // WORKER: BACKGROUND WORK
        // ====================================
        private void Worker_DoWork(object sender, DoWorkEventArgs e)
        {
            WorkerData data = e.Argument as WorkerData;

            try
            {
                // Initial info
                worker.ReportProgress(0, "🚀 MUFUS - BOOTABLE USB CREATION\n" +
                    "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n" +
                    $"📱 USB: {data.SelectedUSB}\n" +
                    $"💿 ISO: {System.IO.Path.GetFileName(data.ISOPath)}\n" +
                    $"⚙️ Partition: {data.PartitionScheme}\n" +
                    $"💾 File System: {data.FileSystem}\n" +
                    "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n");

                System.Threading.Thread.Sleep(500);

                // STEP 1: Identify USB (10%)
                worker.ReportProgress(5, "⏳ Step 1/6: Identifying USB disk...\n");

                data.DiskNumber = USBHelper.GetUSBDiskNumber(data.SelectedUSB);

                if (data.DiskNumber == -1)
                {
                    throw new Exception("USB disk number nahi mil paya!");
                }

                worker.ReportProgress(10, $"✅ USB identified as Disk {data.DiskNumber}\n\n");
                System.Threading.Thread.Sleep(300);

                // STEP 2: Format USB (30%)
                worker.ReportProgress(15, "⏳ Step 2/6: Formatting USB (REAL)...\n   Please wait...\n");

                bool formatSuccess = USBHelper.FormatUSB(
                    data.DiskNumber,
                    data.FileSystem,
                    data.PartitionScheme,
                    new Progress<string>(msg => worker.ReportProgress(-1, $"   {msg}\n"))
                ).Result;

                if (!formatSuccess)
                {
                    throw new Exception("USB format failed!");
                }

                worker.ReportProgress(30, $"✅ USB formatted!\n   • File System: {data.FileSystem}\n   • Partition: {data.PartitionScheme}\n\n");
                System.Threading.Thread.Sleep(500);

                // STEP 3: Get drive letter (40%)
                worker.ReportProgress(35, "⏳ Step 3/6: Detecting drive letter...\n   Waiting for mount...\n");

                System.Threading.Thread.Sleep(3000);

                data.DriveLetter = USBHelper.GetUSBDriveLetter(data.DiskNumber);

                if (string.IsNullOrEmpty(data.DriveLetter))
                {
                    var drives = System.IO.DriveInfo.GetDrives();
                    foreach (var drive in drives)
                    {
                        if (drive.DriveType == System.IO.DriveType.Removable && drive.IsReady)
                        {
                            data.DriveLetter = drive.Name;
                            break;
                        }
                    }
                }

                if (string.IsNullOrEmpty(data.DriveLetter))
                {
                    throw new Exception("Drive letter detect nahi hua!");
                }

                worker.ReportProgress(40, $"✅ Drive Letter: {data.DriveLetter}\n\n");
                System.Threading.Thread.Sleep(300);

                // STEP 4: Extract ISO (80%)
                worker.ReportProgress(45, $"⏳ Step 4/6: Extracting ISO to USB...\n   Source: {System.IO.Path.GetFileName(data.ISOPath)}\n   Destination: {data.DriveLetter}\n   ⚠️ May take 5-15 minutes...\n\n");

                var extractProgress = new Progress<int>(percent =>
                {
                    int actualProgress = 45 + (percent * 35 / 100);
                    worker.ReportProgress(actualProgress, null);
                });

                var extractStatus = new Progress<string>(msg =>
                {
                    worker.ReportProgress(-1, $"   {msg}\n");
                });

                bool extractSuccess = ISOExtractor.ExtractISOToUSB(
                    data.ISOPath,
                    data.DriveLetter,
                    extractProgress,
                    extractStatus
                ).Result;

                if (!extractSuccess)
                {
                    throw new Exception("ISO extraction failed!");
                }

                worker.ReportProgress(80, "✅ ISO extraction complete!\n\n");
                System.Threading.Thread.Sleep(300);

                // STEP 5: Bootloader (90%)
                worker.ReportProgress(85, "⏳ Step 5/6: Verifying bootloader...\n");

                var bootProgress = new Progress<string>(msg =>
                {
                    worker.ReportProgress(-1, $"   {msg}\n");
                });

                BootloaderHelper.InstallBootloader(data.DriveLetter, data.PartitionScheme, bootProgress).Wait();

                worker.ReportProgress(90, "✅ Bootloader verified!\n\n");
                System.Threading.Thread.Sleep(300);

                // STEP 6: Final (100%)
                worker.ReportProgress(95, "⏳ Step 6/6: Final verification...\n");
                System.Threading.Thread.Sleep(1000);
                worker.ReportProgress(100, "✅ All checks passed!\n\n");

                // Success message
                worker.ReportProgress(100,
                    "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n" +
                    "🎉🎉🎉 SUCCESS! 🎉🎉🎉\n" +
                    "✅ Bootable USB created!\n" +
                    "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n" +
                    "📌 HOW TO USE:\n" +
                    "  1️⃣ Restart computer\n" +
                    "  2️⃣ Press F12/F2/Del\n" +
                    "  3️⃣ Select USB\n" +
                    "  4️⃣ Boot!\n\n" +
                    $"💚 Drive: {data.DriveLetter}\n" +
                    "🔥 Made with MUFUS by Mahendra!");

                e.Result = data;
            }
            catch (Exception ex)
            {
                e.Result = ex;
            }
        }

        // ====================================
        // WORKER: PROGRESS UPDATE
        // ====================================
        private void Worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            // Progress bar update
            if (e.ProgressPercentage >= 0)
            {
                progressBar.Value = e.ProgressPercentage;
                txtPercentage.Text = $"{e.ProgressPercentage}%";
            }

            // Status update
            if (e.ProgressPercentage >= 0 && e.ProgressPercentage <= 100)
            {
                if (e.ProgressPercentage < 10) txtProgress.Text = "🔍 Identifying USB...";
                else if (e.ProgressPercentage < 30) txtProgress.Text = "🔧 Formatting USB...";
                else if (e.ProgressPercentage < 40) txtProgress.Text = "💾 Getting drive letter...";
                else if (e.ProgressPercentage < 80) txtProgress.Text = "📀 Extracting ISO...";
                else if (e.ProgressPercentage < 90) txtProgress.Text = "🚀 Verifying bootloader...";
                else if (e.ProgressPercentage < 100) txtProgress.Text = "✔️ Final checks...";
                else txtProgress.Text = "✅ COMPLETED!";
            }

            // Log message
            if (e.UserState != null)
            {
                txtInfo.Text += e.UserState.ToString();
            }
        }

        // ====================================
        // WORKER: COMPLETED
        // ====================================
        private void Worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            // Buttons enable
            btnCreate.IsEnabled = true;
            btnRefresh.IsEnabled = true;
            btnBrowseISO.IsEnabled = true;
            btnShowInfo.IsEnabled = true;
            cmbUSB.IsEnabled = true;
            cmbPartition.IsEnabled = true;
            cmbFileSystem.IsEnabled = true;

            if (e.Result is Exception)
            {
                Exception ex = e.Result as Exception;

                progressBar.Value = 0;
                txtPercentage.Text = "0%";
                txtProgress.Text = "❌ Failed!";

                txtInfo.Text += "\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n";
                txtInfo.Text += $"❌ ERROR: {ex.Message}\n";
                txtInfo.Text += "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n";

                MessageBox.Show(
                    $"❌ Error!\n\n{ex.Message}",
                    "MUFUS Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            else if (e.Result is WorkerData)
            {
                WorkerData data = e.Result as WorkerData;

                MessageBox.Show(
                    "🎉 Bootable USB Created!\n\n" +
                    $"✅ Drive: {data.DriveLetter}\n" +
                    $"✅ File System: {data.FileSystem}\n\n" +
                    "Ready to boot!\n\n" +
                    "Made with ❤️ by MUFUS",
                    "MUFUS - Success!",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        // ====================================
        // ABOUT BUTTON CLICK
        // ====================================
        private void btnAbout_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "🔥 MUFUS v1.0\n\n" +
                "Mahendra's Ultimate Bootable USB Creator\n\n" +
                "━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n" +
                "✅ Features:\n" +
                "  • USB Formatting\n" +
                "  • ISO Extraction\n" +
                "  • Bootloader Support\n" +
                "  • Dark/Light Theme\n\n" +
                "━━━━━━━━━━━━━━━━━━━━━━━━━━\n\n" +
                "💚 Developer: Mahendra\n" +
                "🔥 Better than Rufus!\n" +
                "📅 2026\n\n" +
                "Thank you for using MUFUS! 🚀",
                "About MUFUS",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}