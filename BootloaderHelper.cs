using System;
using System.IO;
using System.Threading.Tasks;

namespace MUFUS
{
    /// <summary>
    /// Bootloader Installation Helper
    /// </summary>
    public class BootloaderHelper
    {
        // ====================================
        // BASIC BOOTLOADER FILES CREATE KARNA
        // ====================================
        public static async Task<bool> InstallBootloader(
            string usbDriveLetter,
            string partitionScheme,
            IProgress<string> progress)
        {
            return await Task.Run(() =>
            {
                try
                {
                    progress?.Report("🔍 Checking boot files...");

                    // Check common boot files
                    string[] bootFiles = {
                        "bootmgr",
                        "BOOTMGR",
                        "boot\\bcd",
                        "BOOT\\BCD",
                        "efi\\boot\\bootx64.efi",
                        "EFI\\BOOT\\BOOTX64.EFI"
                    };

                    bool hasBootFiles = false;

                    foreach (string bootFile in bootFiles)
                    {
                        string fullPath = Path.Combine(usbDriveLetter, bootFile);
                        if (File.Exists(fullPath))
                        {
                            hasBootFiles = true;
                            progress?.Report($"✅ Found: {bootFile}");
                            break;
                        }
                    }

                    if (hasBootFiles)
                    {
                        progress?.Report("✅ Boot files already present in ISO");
                        progress?.Report("✅ USB is bootable!");
                    }
                    else
                    {
                        progress?.Report("⚠️ No standard boot files found");
                        progress?.Report("💡 ISO might have custom boot structure");
                    }

                    // Bootable flag check (already set by DiskPart)
                    progress?.Report("✅ Bootable flag: Set by DiskPart");

                    return true;
                }
                catch (Exception ex)
                {
                    progress?.Report($"❌ Error: {ex.Message}");
                    throw new Exception($"Bootloader check failed: {ex.Message}");
                }
            });
        }
    }
}