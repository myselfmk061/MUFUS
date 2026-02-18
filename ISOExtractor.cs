using System;
using System.IO;
using System.Threading.Tasks;

namespace MUFUS
{
    public class ISOExtractor
    {
        // ====================================
        // ISO FILE KO USB MEIN EXTRACT KARNA
        // ====================================
        public static async Task<bool> ExtractISOToUSB(
            string isoPath,
            string usbDriveLetter,
            IProgress<int> progressPercent,
            IProgress<string> progressStatus)
        {
            return await Task.Run(() =>
            {
                try
                {
                    progressStatus?.Report("🔍 Checking ISO file...");

                    if (!File.Exists(isoPath))
                    {
                        throw new Exception($"ISO file nahi mili: {isoPath}");
                    }

                    FileInfo isoFileInfo = new FileInfo(isoPath);
                    long isoSize = isoFileInfo.Length / 1024 / 1024;
                    progressStatus?.Report($"✅ ISO found: {isoSize} MB");

                    if (!Directory.Exists(usbDriveLetter))
                    {
                        throw new Exception($"USB drive nahi mila: {usbDriveLetter}");
                    }

                    progressStatus?.Report($"✅ USB drive ready: {usbDriveLetter}");
                    progressPercent?.Report(10);

                    // PowerShell command se ISO mount karo
                    progressStatus?.Report("📂 Mounting ISO file...");

                    string mountedDrive = MountISO(isoPath);

                    if (string.IsNullOrEmpty(mountedDrive))
                    {
                        throw new Exception("ISO mount nahi ho paya!");
                    }

                    progressStatus?.Report($"✅ ISO mounted at: {mountedDrive}");
                    progressPercent?.Report(20);

                    // Files copy karo
                    progressStatus?.Report("🚀 Copying files to USB...");

                    bool copySuccess = CopyDirectory(mountedDrive, usbDriveLetter, progressPercent, progressStatus);

                    // ISO unmount karo
                    progressStatus?.Report("📤 Unmounting ISO...");
                    UnmountISO(isoPath);

                    if (copySuccess)
                    {
                        progressPercent?.Report(100);
                        progressStatus?.Report("🎉 ISO extraction complete!");
                        return true;
                    }
                    else
                    {
                        throw new Exception("Files copy nahi ho payi!");
                    }
                }
                catch (Exception ex)
                {
                    progressStatus?.Report($"❌ ERROR: {ex.Message}");
                    throw new Exception($"ISO extraction failed: {ex.Message}");
                }
            });
        }

        // ====================================
        // ISO MOUNT KARNA (Windows built-in)
        // ====================================
        private static string MountISO(string isoPath)
        {
            try
            {
                // PowerShell command to mount ISO
                var process = new System.Diagnostics.Process();
                process.StartInfo.FileName = "powershell.exe";
                process.StartInfo.Arguments = $"-Command \"(Mount-DiskImage -ImagePath '{isoPath}' -PassThru | Get-Volume).DriveLetter\"";
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.CreateNoWindow = true;

                process.Start();
                string output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();

                if (!string.IsNullOrEmpty(output))
                {
                    return output + ":\\";
                }

                return "";
            }
            catch
            {
                return "";
            }
        }

        // ====================================
        // ISO UNMOUNT KARNA
        // ====================================
        private static void UnmountISO(string isoPath)
        {
            try
            {
                var process = new System.Diagnostics.Process();
                process.StartInfo.FileName = "powershell.exe";
                process.StartInfo.Arguments = $"-Command \"Dismount-DiskImage -ImagePath '{isoPath}'\"";
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.CreateNoWindow = true;

                process.Start();
                process.WaitForExit();
            }
            catch { }
        }

        // ====================================
        // DIRECTORY COPY KARNA
        // ====================================
        private static bool CopyDirectory(string source, string destination, IProgress<int> progressPercent, IProgress<string> progressStatus)
        {
            try
            {
                // Source directory ki info
                DirectoryInfo sourceDir = new DirectoryInfo(source);

                if (!sourceDir.Exists)
                {
                    return false;
                }

                // Total files count karo
                FileInfo[] allFiles = sourceDir.GetFiles("*", SearchOption.AllDirectories);
                int totalFiles = allFiles.Length;
                int copiedFiles = 0;

                progressStatus?.Report($"📊 Total files: {totalFiles}");

                // Pehle saari directories banao
                DirectoryInfo[] dirs = sourceDir.GetDirectories("*", SearchOption.AllDirectories);
                foreach (DirectoryInfo dir in dirs)
                {
                    string targetDir = dir.FullName.Replace(source, destination);
                    if (!Directory.Exists(targetDir))
                    {
                        Directory.CreateDirectory(targetDir);
                    }
                }

                progressStatus?.Report($"📁 Created {dirs.Length} folders");
                progressPercent?.Report(25);

                // Files copy karo
                foreach (FileInfo file in allFiles)
                {
                    try
                    {
                        string targetFile = file.FullName.Replace(source, destination);
                        string targetDir = Path.GetDirectoryName(targetFile);

                        if (!Directory.Exists(targetDir))
                        {
                            Directory.CreateDirectory(targetDir);
                        }

                        file.CopyTo(targetFile, true);
                        copiedFiles++;

                        // Progress update (25% to 95%)
                        int progress = 25 + (copiedFiles * 70 / totalFiles);
                        progressPercent?.Report(progress);

                        // Har 100 files par status update
                        if (copiedFiles % 100 == 0)
                        {
                            progressStatus?.Report($"📁 Copied {copiedFiles}/{totalFiles} files");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Skip: {file.Name} - {ex.Message}");
                    }
                }

                progressStatus?.Report($"✅ Copied {copiedFiles}/{totalFiles} files successfully!");
                progressPercent?.Report(98);

                return true;
            }
            catch (Exception ex)
            {
                progressStatus?.Report($"❌ Copy error: {ex.Message}");
                return false;
            }
        }

        // ====================================
        // ISO FILE KI INFO NIKALNA
        // ====================================
        public static ISOInfo GetISOInfo(string isoPath)
        {
            try
            {
                if (!File.Exists(isoPath))
                    return new ISOInfo { IsValid = false };

                FileInfo fileInfo = new FileInfo(isoPath);

                return new ISOInfo
                {
                    FileName = fileInfo.Name,
                    FilePath = fileInfo.FullName,
                    FileSize = fileInfo.Length,
                    FileSizeFormatted = FormatBytes(fileInfo.Length),
                    FileCount = 0,
                    FolderCount = 0,
                    IsValid = true
                };
            }
            catch
            {
                return new ISOInfo { IsValid = false };
            }
        }

        // ====================================
        // BYTES FORMAT KARNA
        // ====================================
        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double size = bytes;
            int order = 0;

            while (size >= 1024 && order < sizes.Length - 1)
            {
                size /= 1024;
                order++;
            }

            return $"{size:0.##} {sizes[order]}";
        }
    }

    // ====================================
    // ISO INFO CLASS
    // ====================================
    public class ISOInfo
    {
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public long FileSize { get; set; }
        public string FileSizeFormatted { get; set; }
        public int FileCount { get; set; }
        public int FolderCount { get; set; }
        public bool IsValid { get; set; }
    }
}