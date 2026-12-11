// OSC, MIDI & Stream Deck Bridge — Extensão oficial do Neoveg.
// Licença: Apache-2.0. Obra original em sala limpa.

using System;
using System.IO;
using System.Text;
using ScriptPortal.Vegas;

public class OscMidiStreamDeckBridge : ICustomCommandModule
{
    private Vegas vegas;

    public void InitializeModule(Vegas v) { vegas = v; }

    public System.Collections.ICollection GetCustomCommands()
    {
        var cmd = new CustomCommand(CommandCategory.Tools, "NeovegOscMidiBridge");
        cmd.DisplayName = "OSC, MIDI & Stream Deck Bridge";
        cmd.Invoked += (s, e) => Run();
        return new CustomCommand[] { cmd };
    }

    private void Run()
    {
        if (vegas == null || vegas.Project == null) return;
        string dir = !string.IsNullOrEmpty(vegas.Project.FilePath)
            ? (Path.GetDirectoryName(vegas.Project.FilePath) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))
            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string outPath = Path.Combine(dir, "neoveg_streamdeck_osc_profile.json");
        string json =
            "{\n" +
            "  \"protocol\": \"neoveg-bridge-v1\",\n" +
            "  \"bindings\": [\n" +
            "    {\"label\": \"Play/Pause\", \"command_id\": \"transport.play_pause\", \"osc\": \"/neoveg/play\", \"midi_cc\": 20},\n" +
            "    {\"label\": \"Dividir (S)\", \"command_id\": \"edit.split\", \"osc\": \"/neoveg/split\", \"midi_cc\": 21},\n" +
            "    {\"label\": \"Marcador (M)\", \"command_id\": \"insert.marker\", \"osc\": \"/neoveg/marker\", \"midi_cc\": 22},\n" +
            "    {\"label\": \"Região (R)\", \"command_id\": \"insert.region\", \"osc\": \"/neoveg/region\", \"midi_cc\": 23},\n" +
            "    {\"label\": \"Desfazer\", \"command_id\": \"edit.undo\", \"osc\": \"/neoveg/undo\", \"midi_cc\": 24},\n" +
            "    {\"label\": \"Refazer\", \"command_id\": \"edit.redo\", \"osc\": \"/neoveg/redo\", \"midi_cc\": 25},\n" +
            "    {\"label\": \"Renderizar como...\", \"command_id\": \"file.render_as\", \"osc\": \"/neoveg/render\", \"midi_cc\": 26}\n" +
            "  ]\n" +
            "}\n";
        File.WriteAllText(outPath, json, new UTF8Encoding(false));
        vegas.ShowMessage("OSC/MIDI/Stream Deck: perfil de comandos exportado em " + outPath);
    }
}
