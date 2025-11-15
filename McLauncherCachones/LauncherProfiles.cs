using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

public class LauncherProfiles
{
    // Clases internas para mapear el JSON
    private class Profile
    {
        public string name { get; set; }
        public string lastVersionId { get; set; }
        public string gameDir { get; set; }
        public string javaArgs { get; set; } = "";
        public string launcherVisibilityOnGameClose { get; set; } = "keep";
    }

    private class Root
    {
        public Dictionary<string, Profile> profiles { get; set; } = new Dictionary<string, Profile>();
        public string selectedProfile { get; set; }
    }

    public static void CreateOrUpdateProfile(string minecraftFolderPath, string versionId, string name)
    {
        try
        {
            var profilePath = Path.Combine(minecraftFolderPath, "launcher_profiles.json");
            Root launcherProfiles;

            if (File.Exists(profilePath))
            {
                var json = File.ReadAllText(profilePath);
                launcherProfiles = JsonSerializer.Deserialize<Root>(json) ?? new Root();
            }
            else
            {
                launcherProfiles = new Root();
            }

            var defaultProfile = new Profile
            {
                name = name,
                lastVersionId = versionId,
                gameDir = ".minecraft",
                javaArgs = "",
                launcherVisibilityOnGameClose = "keep"
            };

            launcherProfiles.profiles["default"] = defaultProfile;
            launcherProfiles.selectedProfile = "default";

            var options = new JsonSerializerOptions { WriteIndented = true };
            var newJson = JsonSerializer.Serialize(launcherProfiles, options);

            File.WriteAllText(profilePath, newJson);

            MessageBox.Show($"launcher_profiles.json creado/actualizado en:\n{profilePath}", "Éxito");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error creando launcher_profiles.json:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}