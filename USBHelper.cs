using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Text;
using System.Threading.Tasks;

namespace MUFUS
{
    /// <summary>
    /// USB Operations ke liye Helper Class
    /// </summary>
    public class USBHelper
    {
        // ====================================
        // USB DISK NUMBER NIKALNA
        // ====================================
        public static int GetUSBDiskNumber(string usbDeviceName)
        {
            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_DiskDrive WHERE InterfaceType='USB'");

                foreach (ManagementObject drive in searcher.Get())
                {
                    string caption = drive["Caption"]?.ToString() ?? "";

                    if (caption.Contains(usbDeviceName.Split('-')[0].Trim()))
                    {
                        // DeviceID se disk number nikalo
                        // Example: \\.\PHYSICALDRIVE1 se "1" nikalna hai
                        string deviceID = drive["DeviceID"]?.ToString() ?? "";
                        string diskNumber = deviceID.Replace("\\\\.\\PHYSICALDRIVE", "");

                        return int.Parse(diskNumber);
                    }
                }

                return -1; // Not found
            }
            catch (Exception ex)
            {
                throw new Exception($"USB disk number nahi mil paya: {ex.Message}");
            }
        }

        // ====================================
        // USB KO FORMAT KARNA (DiskPart Use Karke)
        // ====================================
        public static async Task<bool> FormatUSB(int diskNumber, string fileSystem, string partitionScheme, IProgress<string> progress)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // DiskPart script banao
                    string scriptPath = Path.Combine(Path.GetTempPath(), "mufus_diskpart.txt");

                    StringBuilder script = new StringBuilder();

                    // DiskPart commands
                    script.AppendLine($"select disk {diskNumber}");
                    script.AppendLine("clean");

                    // Partition scheme ke according
                    if (partitionScheme.Contains("GPT"))
                    {
                        script.AppendLine("convert gpt");
                        script.AppendLine("create partition primary");
                    }
                    else // MBR
                    {
                        script.AppendLine("convert mbr");
                        script.AppendLine("create partition primary");
                        script.AppendLine("active");
                    }

                    script.AppendLine("format quick fs=" + fileSystem.ToLower());
                    script.AppendLine("assign");
                    script.AppendLine("exit");

                    // Script file mein save karo
                    File.WriteAllText(scriptPath, script.ToString());

                    progress?.Report("📝 DiskPart script created");
                    System.Threading.Thread.Sleep(500);

                    // DiskPart run karo
                    progress?.Report("🔧 Executing DiskPart commands");

                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = "diskpart.exe",
                        Arguments = $"/s \"{scriptPath}\"",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        Verb = "runas"
                    };

                    using (Process process = Process.Start(psi))
                    {
                        string output = process.StandardOutput.ReadToEnd();
                        string error = process.StandardError.ReadToEnd();

                        process.WaitForExit();

                        if (process.ExitCode != 0)
                        {
                            throw new Exception($"DiskPart failed: {error}");
                        }

                        progress?.Report("✅ DiskPart completed");
                    }

                    // Temporary file delete karo
                    if (File.Exists(scriptPath))
                        File.Delete(scriptPath);

                    return true;
                }
                catch (Exception ex)
                {
                    progress?.Report($"❌ Error: {ex.Message}");
                    throw new Exception($"USB format error: {ex.Message}");
                }
            });
        }

        // ====================================
        // USB DRIVE LETTER NIKALNA - IMPROVED
        // ====================================
        public static string GetUSBDriveLetter(int diskNumber)
        {
            try
            {
                // Method 1: WMI se nikalo
                ManagementObjectSearcher partitionSearcher = new ManagementObjectSearcher(
                    $"ASSOCIATORS OF {{Win32_DiskDrive.DeviceID='\\\\.\\PHYSICALDRIVE{diskNumber}'}} " +
                    "WHERE AssocClass=Win32_DiskDriveToDiskPartition");

                foreach (ManagementObject partition in partitionSearcher.Get())
                {
                    ManagementObjectSearcher logicalSearcher = new ManagementObjectSearcher(
                        $"ASSOCIATORS OF {{Win32_DiskPartition.DeviceID='{partition["DeviceID"]}'}} " +
                        "WHERE AssocClass=Win32_LogicalDiskToPartition");

                    foreach (ManagementObject logical in logicalSearcher.Get())
                    {
                        string driveLetter = logical["DeviceID"]?.ToString() ?? "";
                        if (!string.IsNullOrEmpty(driveLetter))
                        {
                            return driveLetter; // E:, F:, etc
                        }
                    }
                }

                // Method 2: Agar upar se nahi mila, to all removable drives check karo
                System.Threading.Thread.Sleep(2000); // Wait for mount

                DriveInfo[] drives = DriveInfo.GetDrives();
                foreach (DriveInfo drive in drives)
                {
                    if (drive.DriveType == DriveType.Removable && drive.IsReady)
                    {
                        return drive.Name; // E:\, F:\, etc
                    }
                }

                return "";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Drive letter error: {ex.Message}");
                return "";
            }
        }

        // ====================================
        // ISO FILES KO USB MEIN COPY KARNA
        // ====================================
        public static async Task<bool> CopyISOToUSB(string isoPath, string usbDrive, IProgress<int> progress)
        {
            try
            {
                // Yahan hum 7-Zip ya built-in .NET methods use karenge
                // Abhi ke liye simulation

                for (int i = 0; i <= 100; i += 5)
                {
                    progress?.Report(i);
                    await Task.Delay(100);
                }

                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"ISO copy karne mein error: {ex.Message}");
            }
        }
    }
}