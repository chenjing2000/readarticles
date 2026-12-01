using System.IO;
using System.Security.Cryptography;
using System.Text;
using ReadArticles.Infrastructure;
using ReadArticles.Models;
using ReadArticles.Services;

internal static class BackupChecks
{
    internal static void Run()
    {
        Program.Run("settings keep exactly one verified pre-save backup and can restore it", () =>
        {
            string settingsPath = ReaderSettings.PathName;
            string backupPath = AppPaths.SettingsBackupFile;
            byte[]? settingsBefore = File.Exists(settingsPath) ? File.ReadAllBytes(settingsPath) : null;
            byte[]? backupBefore = File.Exists(backupPath) ? File.ReadAllBytes(backupPath) : null;
            try
            {
                if (File.Exists(settingsPath)) File.Delete(settingsPath);
                if (File.Exists(backupPath)) File.Delete(backupPath);
                var first = new ReaderSettings { ForwardStep = 4, Accent = "uk", ExcludedFolders = "" };
                first.Save();
                Program.Check(!File.Exists(backupPath));
                var second = new ReaderSettings { ForwardStep = 7, Accent = "us", ExcludedFolders = "video, 结果" };
                second.Save();
                Program.Check(File.Exists(backupPath));
                var loadedSecond = ReaderSettings.Load(out _);
                Program.Check(loadedSecond.ForwardStep == 7 && loadedSecond.ExcludedFolders == "video, 结果");
                Program.Check(JsonFiles.Fingerprint(backupPath) == JsonFiles.Fingerprint(Encoding.UTF8.GetBytes(File.ReadAllText(backupPath))));
                var third = new ReaderSettings { ForwardStep = 10, Accent = "uk" };
                third.Save();
                Program.Check(Directory.GetFiles(AppPaths.SettingsBackupDirectory, "*.bak").Length == 1);
                Program.Check(JsonFiles.Fingerprint(backupPath) != JsonFiles.Fingerprint(settingsPath));
                ReaderSettings.RestoreLatestBackup();
                var restored = ReaderSettings.Load(out var warning);
                Program.Check(restored.ExcludedFolders == "video, 结果");
                Program.Check(warning == null && restored.ForwardStep == 7 && restored.Accent == "us");
                Program.Check(Directory.GetFiles(AppPaths.SettingsBackupDirectory, "*.bak").Length == 1);

                // If settings become corrupt while the app is open, saving must not
                // overwrite the damaged source or destroy the last valid backup.
                byte[] savedSettings = File.ReadAllBytes(settingsPath);
                string backupFingerprint = JsonFiles.Fingerprint(backupPath);
                File.WriteAllText(settingsPath, "{ invalid json");
                string corruptFingerprint = JsonFiles.Fingerprint(settingsPath);
                try
                {
                    try
                    {
                        new ReaderSettings { ForwardStep = 15 }.Save();
                        throw new Exception("Corrupt settings were overwritten.");
                    }
                    catch (System.Text.Json.JsonException) { }
                    Program.Check(JsonFiles.Fingerprint(settingsPath) == corruptFingerprint);
                    Program.Check(JsonFiles.Fingerprint(backupPath) == backupFingerprint);
                }
                finally { File.WriteAllBytes(settingsPath, savedSettings); }

                var corruptFilesBefore = Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt");
                File.WriteAllText(settingsPath, "{ invalid json");
                string damagedHash = JsonFiles.Fingerprint(settingsPath);
                string validBackupHash = JsonFiles.Fingerprint(backupPath);
                var recovered = ReaderSettings.Load(out warning);
                Program.Check(recovered.ForwardStep == 10 && recovered.Accent == "uk");
                Program.Check(JsonFiles.Fingerprint(backupPath) == validBackupHash &&
                    Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt")
                        .Except(corruptFilesBefore).Any(copy => JsonFiles.Fingerprint(copy) == damagedHash));
                Program.Check(warning != null && warning.Contains("已从最近一次有效备份恢复", StringComparison.Ordinal));
                Program.Check(Directory.GetFiles(AppPaths.SettingsBackupDirectory, "*.bak").Length == 1);
                foreach (string corrupt in Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt"))
                    if (!corruptFilesBefore.Contains(corrupt, StringComparer.OrdinalIgnoreCase)) File.Delete(corrupt);
            }
            finally
            {
                RestoreFile(settingsPath, settingsBefore);
                RestoreFile(backupPath, backupBefore);
            }
        });

        Program.Run("blocked startup recovery retains original and verified backup", () =>
        {
            string path = ReaderSettings.PathName;
            string backup = AppPaths.SettingsBackupFile;
            byte[]? old = File.Exists(path) ? File.ReadAllBytes(path) : null;
            byte[]? oldBackup = File.Exists(backup) ? File.ReadAllBytes(backup) : null;
            Directory.CreateDirectory(AppPaths.ConfigDirectory);
            var priorCopies = Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt");
            try
            {
                JsonFiles.WriteAtomic(backup, new ReaderSettings { ForwardStep = 19 });
                File.WriteAllText(path, "{ corrupt");
                string damaged = JsonFiles.Fingerprint(path);
                string valid = JsonFiles.Fingerprint(backup);
                ReaderSettings fallback;
                using (var blocker = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    fallback = ReaderSettings.Load(out var warning);
                    Program.Check(warning is not null && fallback.ForwardStep == 4 &&
                        JsonFiles.Fingerprint(path) == damaged && JsonFiles.Fingerprint(backup) == valid);
                    Program.Check(Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt")
                        .Except(priorCopies).Any(copy => JsonFiles.Fingerprint(copy) == damaged));
                }
                try { fallback.Save(); throw new Exception("Unconfirmed fallback was saved."); }
                catch (IOException) { }
                Program.Check(JsonFiles.Fingerprint(path) == damaged && JsonFiles.Fingerprint(backup) == valid);
                var recovered = ReaderSettings.Load(out var recoveryWarning);
                Program.Check(recoveryWarning is not null && recovered.ForwardStep == 19 &&
                    JsonFiles.Fingerprint(path) == valid && JsonFiles.Fingerprint(backup) == valid);
            }
            finally
            {
                RestoreFile(path, old);
                RestoreFile(backup, oldBackup);
                foreach (string copy in Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt").Except(priorCopies))
                    File.Delete(copy);
            }
        });

        Program.Run("invalid exclusion field recovers independently and preserves valid backup", () =>
        {
            string path = ReaderSettings.PathName;
            string backup = AppPaths.SettingsBackupFile;
            byte[]? old = File.Exists(path) ? File.ReadAllBytes(path) : null;
            byte[]? oldBackup = File.Exists(backup) ? File.ReadAllBytes(backup) : null;
            Directory.CreateDirectory(AppPaths.ConfigDirectory);
            var priorCopies = Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt");
            try
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(backup)) File.Delete(backup);
                new ReaderSettings { Accent = "uk" }.Save();
                var valid = new ReaderSettings { Accent = "us", ForwardStep = 10, Library = @"C:\Library" };
                valid.Appearance.Body.Size = 17;
                valid.Save();
                string backupHash = JsonFiles.Fingerprint(backup);
                valid.ExcludedFolders = "audio*";
                JsonFiles.WriteAtomic(path, valid);
                string invalidHash = JsonFiles.Fingerprint(path);

                var loaded = ReaderSettings.Load(out var warning);
                Program.Check(warning is not null && loaded.ExcludedFolders == ReaderSettings.DefaultExcludedFolders &&
                    loaded.Accent == "us" && loaded.ForwardStep == 10 &&
                    loaded.Library == @"C:\Library" && loaded.Appearance.Body.Size == 17);
                Program.Check(JsonFiles.Fingerprint(path) == invalidHash &&
                    JsonFiles.Fingerprint(backup) == backupHash);
                loaded.Save();
                Program.Check(JsonFiles.Fingerprint(backup) == backupHash);
                Program.Check(Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt")
                    .Except(priorCopies).Any(copy => JsonFiles.Fingerprint(copy) == invalidHash));
                var repaired = ReaderSettings.Load(out warning);
                Program.Check(warning is null && repaired.ExcludedFolders == ReaderSettings.DefaultExcludedFolders &&
                    repaired.Accent == "us" && repaired.Appearance.Body.Size == 17);

                foreach (string invalidValue in new[] { "42", "[]", "{}" })
                {
                    var document = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
                    document["ExcludedFolders"] = System.Text.Json.Nodes.JsonNode.Parse(invalidValue);
                    File.WriteAllText(path, document.ToJsonString());
                    string badHash = JsonFiles.Fingerprint(path);
                    repaired = ReaderSettings.Load(out warning);
                    Program.Check(warning is not null && repaired.ExcludedFolders == ReaderSettings.DefaultExcludedFolders &&
                        repaired.Accent == "us" && repaired.ForwardStep == 10 && repaired.Library == @"C:\Library" &&
                        repaired.Appearance.Body.Size == 17 && JsonFiles.Fingerprint(path) == badHash);
                    repaired.Save();
                    Program.Check(JsonFiles.Fingerprint(backup) == backupHash &&
                        Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt")
                            .Except(priorCopies).Any(copy => JsonFiles.Fingerprint(copy) == badHash));
                }
                repaired.ExcludedFolders = "audio*";
                string currentHash = JsonFiles.Fingerprint(path);
                try { repaired.Save(); throw new Exception("Invalid settings were saved."); }
                catch (System.Text.Json.JsonException) { }
                Program.Check(JsonFiles.Fingerprint(path) == currentHash &&
                    JsonFiles.Fingerprint(backup) == backupHash);
            }
            finally
            {
                RestoreFile(path, old);
                RestoreFile(backup, oldBackup);
                foreach (string copy in Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt").Except(priorCopies))
                    File.Delete(copy);
            }
        });

        Program.Run("settings restore preserves invalid sources and rejects non-current backups", () =>
        {
            string path = ReaderSettings.PathName;
            string backup = AppPaths.SettingsBackupFile;
            byte[]? old = File.Exists(path) ? File.ReadAllBytes(path) : null;
            byte[]? oldBackup = File.Exists(backup) ? File.ReadAllBytes(backup) : null;
            Directory.CreateDirectory(AppPaths.ConfigDirectory);
            var priorCopies = Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt");
            try
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(backup)) File.Delete(backup);
                new ReaderSettings { Accent = "us", ExcludedFolders = "video" }.Save();
                new ReaderSettings { Accent = "uk" }.Save();
                byte[] validBackup = File.ReadAllBytes(backup);
                string backupHash = JsonFiles.Fingerprint(backup);
                foreach (string invalid in new[]
                {
                    "{ broken", "{}", """{"Appearance":{},"Audio":null}""",
                    """{"Appearance":{},"Audio":{},"ExcludedFolders":"audio*"}""",
                    """{"Appearance":{},"Audio":{},"ExcludedFolders":[]}"""
                })
                {
                    File.WriteAllText(path, invalid);
                    string invalidHash = JsonFiles.Fingerprint(path);
                    ReaderSettings.RestoreLatestBackup();
                    Program.Check(JsonFiles.Fingerprint(path) == backupHash &&
                        JsonFiles.Fingerprint(backup) == backupHash &&
                        Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt")
                            .Except(priorCopies).Any(copy => JsonFiles.Fingerprint(copy) == invalidHash));
                }

                foreach (string invalid in new[]
                {
                    "{}", """{"Appearance":{},"Audio":null}""",
                    """{"Appearance":{},"Audio":{},"ExcludedFolders":"audio*"}""",
                    """{"Appearance":{},"Audio":{},"ExcludedFolders":[]}"""
                })
                {
                    File.WriteAllText(backup, invalid);
                    string invalidHash = JsonFiles.Fingerprint(backup);
                    try { ReaderSettings.RestoreLatestBackup(); throw new Exception("Invalid backup was restored."); }
                    catch (System.Text.Json.JsonException) { }
                    Program.Check(JsonFiles.Fingerprint(path) == backupHash &&
                        JsonFiles.Fingerprint(backup) == invalidHash);
                }

                File.WriteAllBytes(backup, validBackup);
                File.WriteAllText(path, "{}");
                string obsoleteHash = JsonFiles.Fingerprint(path);
                try { new ReaderSettings().Save(); throw new Exception("Obsolete source was rotated."); }
                catch (System.Text.Json.JsonException) { }
                Program.Check(JsonFiles.Fingerprint(path) == obsoleteHash &&
                    JsonFiles.Fingerprint(backup) == backupHash);
            }
            finally
            {
                RestoreFile(path, old);
                RestoreFile(backup, oldBackup);
                foreach (string copy in Directory.GetFiles(AppPaths.ConfigDirectory, "settings.json.*.corrupt").Except(priorCopies))
                    File.Delete(copy);
            }
        });

        Program.Run("vocabulary keeps one verified backup per source and restores safely", () =>
        {
            string root = Path.Combine(Path.GetTempPath(), "ReadArticles-backup-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                string source = Path.Combine(root, "same-name.vocabulary.json");
                string backupRoot = Path.Combine(root, "backups");
                string BackupPath(string path)
                {
                    string normalized = Path.GetFullPath(path).ToUpperInvariant();
                    string id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
                    return Path.Combine(backupRoot, id + ".bak");
                }

                var initial = new VocabularyData
                {
                    Words = new List<VocabularyEntry>
                    {
                        new() { Word = "alpha", Meanings = new List<Meaning> { new("n.", "first") } }
                    }
                };
                JsonFiles.WriteAtomic(source, initial);
                var repository = new VocabularyRepository(BackupPath);
                var loaded = repository.Load(source);
                var versionTwo = new VocabularyData
                {
                    Words = new List<VocabularyEntry>
                    {
                        new() { Word = "beta", Meanings = new List<Meaning> { new("n.", "second") } }
                    }
                };
                string fingerprintTwo = repository.Save(source, versionTwo, loaded.Fingerprint);
                string backup = BackupPath(source);
                Program.Check(File.Exists(backup));
                Program.Check(repository.Load(backup).Data.Words[0].Word == "alpha" &&
                    JsonFiles.Fingerprint(backup) == loaded.Fingerprint);

                var versionThree = new VocabularyData
                {
                    Words = new List<VocabularyEntry>
                    {
                        new() { Word = "gamma", Meanings = new List<Meaning> { new("n.", "third") } }
                    }
                };
                string fingerprintThree = repository.Save(source, versionThree, fingerprintTwo);
                Program.Check(repository.Load(backup).Data.Words[0].Word == "beta" &&
                    JsonFiles.Fingerprint(backup) == fingerprintTwo);
                Program.Check(Directory.GetFiles(backupRoot, "*.bak").Length == 1);

                repository.RestoreLatestBackup(source, fingerprintThree);
                Program.Check(repository.Load(source).Data.Words[0].Word == "beta");
                Program.Check(repository.Load(backup).Data.Words[0].Word == "gamma");
                Program.Check(Directory.GetFiles(backupRoot, "*.bak").Length == 1);

                File.WriteAllText(source, "{ invalid vocabulary");
                string corruptFingerprint = JsonFiles.Fingerprint(source);
                string validBackupFingerprint = JsonFiles.Fingerprint(backup);
                repository.RestoreLatestBackup(source, null);
                Program.Check(repository.Load(source).Data.Words[0].Word == "gamma");
                Program.Check(repository.Load(backup).Data.Words[0].Word == "gamma");
                Program.Check(JsonFiles.Fingerprint(source) == validBackupFingerprint &&
                    JsonFiles.Fingerprint(backup) == validBackupFingerprint);
                string[] recoveryCopies = Directory.GetFiles(root, "*.corrupt");
                Program.Check(recoveryCopies.Length == 1 &&
                    JsonFiles.Fingerprint(recoveryCopies[0]) == corruptFingerprint);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        });

        Program.Run("vocabulary save aborts when its backup cannot be created", () =>
        {
            string root = Path.Combine(Path.GetTempPath(), "ReadArticles-vocabulary-backup-failure-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                string source = Path.Combine(root, "article.vocabulary.json");
                string blocked = Path.Combine(root, "blocked");
                File.WriteAllText(blocked, "not a directory");
                var original = new VocabularyData
                {
                    Words = new List<VocabularyEntry>
                    {
                        new() { Word = "original", Meanings = new List<Meaning> { new("n.", "original") } }
                    }
                };
                JsonFiles.WriteAtomic(source, original);
                string before = JsonFiles.Fingerprint(source);
                var repository = new VocabularyRepository(_ => Path.Combine(blocked, "backup.bak"));
                var changed = new VocabularyData
                {
                    Words = new List<VocabularyEntry>
                    {
                        new() { Word = "changed", Meanings = new List<Meaning> { new("n.", "changed") } }
                    }
                };
                bool failed = false;
                try { repository.Save(source, changed, before); }
                catch (IOException) { failed = true; }
                catch (UnauthorizedAccessException) { failed = true; }
                Program.Check(failed && JsonFiles.Fingerprint(source) == before);
                Program.Check(repository.Load(source).Data.Words[0].Word == "original");
            }
            finally
            {
                Directory.Delete(root, true);
            }
        });

        Program.Run("same-named vocabulary files in different folders receive separate backup identities", () =>
        {
            string root = Path.Combine(Path.GetTempPath(), "ReadArticles-backup-identity-" + Guid.NewGuid().ToString("N"));
            try
            {
                string first = Path.Combine(root, "one", "vocabulary.json");
                string second = Path.Combine(root, "two", "vocabulary.json");
                string firstBackup = AppPaths.VocabularyBackupFile(first);
                string secondBackup = AppPaths.VocabularyBackupFile(second);
                Program.Check(!string.Equals(firstBackup, secondBackup, StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        });

        Program.Run("restore rejects changed source or backup versions before replacement", () =>
        {
            string root = Path.Combine(Path.GetTempPath(), "ReadArticles-restore-version-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                string source = Path.Combine(root, "source.json");
                string backup = Path.Combine(root, "source.bak");
                File.WriteAllText(source, """{"version":2}""");
                File.WriteAllText(backup, """{"version":1}""");
                string sourceHash = JsonFiles.Fingerprint(source);
                string backupHash = JsonFiles.Fingerprint(backup);
                try
                {
                    BackupFiles.CreateVerifiedBackup(source, backup, backupHash);
                    throw new Exception("Unexpected source was backed up.");
                }
                catch (IOException) { }
                Program.Check(JsonFiles.Fingerprint(source) == sourceHash &&
                    JsonFiles.Fingerprint(backup) == backupHash &&
                    Directory.GetFiles(root, "*.tmp").Length == 0);
                // A changed source must not be accepted even for a new recovery copy.
                string recovery = Path.Combine(root, "source.corrupt");
                try
                {
                    BackupFiles.CreateVerifiedBackup(source, recovery, backupHash);
                    throw new Exception("Unexpected recovery source was copied.");
                }
                catch (IOException) { }
                Program.Check(!File.Exists(recovery) && JsonFiles.Fingerprint(source) == sourceHash &&
                    JsonFiles.Fingerprint(backup) == backupHash &&
                    Directory.GetFiles(root, "*.tmp").Length == 0);
                foreach (bool changeSource in new[] { true, false })
                {
                    string changed = changeSource ? source : backup;
                    byte[] original = File.ReadAllBytes(changed);
                    File.WriteAllText(changed, """{"version":3}""");
                    string beforeSource = JsonFiles.Fingerprint(source);
                    string beforeBackup = JsonFiles.Fingerprint(backup);
                    try
                    {
                        BackupFiles.RestoreLatestBackup(source, backup, sourceHash, backupHash);
                        throw new Exception("Unvalidated file version was restored.");
                    }
                    catch (IOException) { }
                    Program.Check(JsonFiles.Fingerprint(source) == beforeSource &&
                        JsonFiles.Fingerprint(backup) == beforeBackup &&
                        Directory.GetFiles(root, "*.tmp").Length == 0);
                    File.WriteAllBytes(changed, original);
                }
                // The source was expected to be absent, but appeared before commit.
                try
                {
                    BackupFiles.RestoreLatestBackup(source, backup, null, backupHash);
                    throw new Exception("Unexpected source was overwritten.");
                }
                catch (IOException) { }
                Program.Check(JsonFiles.Fingerprint(source) == sourceHash &&
                    JsonFiles.Fingerprint(backup) == backupHash);

                string newPath = Path.Combine(root, "new.json");
                try
                {
                    JsonFiles.WriteAtomic(newPath, new { version = 1 },
                        beforeCommit: () => File.WriteAllText(newPath, """{"version":2}"""), overwrite: false);
                    throw new Exception("Concurrent file creation was overwritten.");
                }
                catch (IOException) { }
                Program.Check(File.ReadAllText(newPath) == """{"version":2}""" &&
                    Directory.GetFiles(root, "*.tmp").Length == 0);
            }
            finally { Directory.Delete(root, true); }
        });

        Program.Run("failed restore rolls the previous valid backup back without changing source", () =>
        {
            string root = Path.Combine(Path.GetTempPath(), "ReadArticles-restore-rollback-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                string source = Path.Combine(root, "source.json");
                string backup = Path.Combine(root, "source.bak");
                File.WriteAllText(source, """{"version":2}""");
                File.WriteAllText(backup, """{"version":1}""");
                string sourceBefore = JsonFiles.Fingerprint(source);
                string backupBefore = JsonFiles.Fingerprint(backup);
                bool failed = false;
                using (var blocker = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    try { BackupFiles.RestoreLatestBackup(source, backup, sourceBefore, backupBefore); }
                    catch (IOException) { failed = true; }
                    catch (UnauthorizedAccessException) { failed = true; }
                }
                Program.Check(failed);
                Program.Check(JsonFiles.Fingerprint(source) == sourceBefore);
                Program.Check(JsonFiles.Fingerprint(backup) == backupBefore);
                Program.Check(Directory.GetFiles(root, "*.tmp", SearchOption.AllDirectories).Length == 0);
            }
            finally { Directory.Delete(root, true); }
        });

        Program.Run("failed backup leaves the source file unchanged", () =>
        {
            string root = Path.Combine(Path.GetTempPath(), "ReadArticles-backup-failure-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                string source = Path.Combine(root, "source.json");
                string blockedDirectory = Path.Combine(root, "blocked");
                File.WriteAllText(source, "{\"version\":1}");
                File.WriteAllText(blockedDirectory, "not a directory");
                string before = File.ReadAllText(source);
                bool failed = false;
                try { BackupFiles.CreateVerifiedBackup(source, Path.Combine(blockedDirectory, "source.bak")); }
                catch (IOException) { failed = true; }
                catch (UnauthorizedAccessException) { failed = true; }
                Program.Check(failed && File.ReadAllText(source) == before);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        });
    }

    private static void RestoreFile(string path, byte[]? content)
    {
        if (content == null)
        {
            if (File.Exists(path)) File.Delete(path);
        }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, content);
        }
    }
}
