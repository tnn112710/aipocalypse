using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace MB13.Aipocalypse.Core.Debugging
{
    // A test scene's dev tools in its pause menu (editor and cheat builds; dev text, not localized, like the console). Each
    // tool is a button running console statements: one option = a one-shot button; more = each press moves to the next
    // option (on / off, 1 / 3 / 5…) and the label shows the current one. A tool with a State statement asks the console which
    // option is on whenever the page opens and after each press; one without it remembers its own presses. Also the scene's
    // dev HUD panels (gun readout, aim trace): hidden at start, dev.gunstats / dev.aimpath. A hidden panel stays active with
    // its view and canvas off, so it still wakes and unsubscribes when the scene goes.
    // Sits on the pause menu (always active); the tools' page is only shown while the menu is.
    [CommandGroup("dev")]
    public sealed class DevToolsPanel : MonoBehaviour
    {
        [Serializable]
        public struct Option
        {
            [Tooltip("Shown after the label (on, 3, Night); also what the tool's State statement answers when it's on")] public string Name;
            [Tooltip("Console statements, several split by ';'")] public string Statement;
        }

        [Serializable]
        public struct Tool
        {
            public string Label;
            public Button Button;
            [Tooltip("One = a one-shot button; more = each press runs the next one")] public List<Option> Options;
            [Tooltip("Statement whose answer names the option that's on; empty = the panel remembers its own presses")] public string State;
            [Tooltip("Run the first option when the scene starts")] public bool ApplyAtStart;
        }

        [SerializeField, Tooltip("The tools' page under the menu: hidden without the console (cheats off)")] GameObject _page;
        [SerializeField, Tooltip("The gun readout (GunReadout with its own Canvas)")] Behaviour _gunStats;
        [SerializeField, Tooltip("The aim trace (AimTrace with its own Canvas)")] Behaviour _aimPath;
        [SerializeField] List<Tool> _tools = new();
        [SerializeField, Tooltip("The last tool's answer")] TMP_Text _status;

        CommandRegistry _registry;
        int[] _current;
        string[][] _names;
        bool _pageShown;

        public IReadOnlyList<Tool> Tools => _tools;

        // The registry exists only with cheats on (ConsoleInstaller).
        [Inject]
        void Construct(IObjectResolver resolver)
        {
            if (!resolver.TryResolve(out _registry))
                return;
            _registry.Add(this);
        }

        void Start()
        {
            if (_page != null)
                _page.SetActive(_registry != null);
            _current = new int[_tools.Count];
            _names = new string[_tools.Count][];
            for (int i = 0; i < _tools.Count; i++)
            {
                List<Option> options = _tools[i].Options;
                _names[i] = new string[options.Count];
                for (int o = 0; o < options.Count; o++)
                    _names[i][o] = options[o].Name;
                int index = i;
                if (_tools[i].Button != null)
                    _tools[i].Button.onClick.AddListener(() => Press(index));
                if (_tools[i].ApplyAtStart && _registry != null && options.Count > 0)
                    Run(options[0].Statement);
                Label(i);
            }
            if (_status != null)
                _status.text = "";
        }

        void OnDestroy() => _registry?.Remove(this);

        // The page opening (the pause menu shows it): read every tool's state again, the console may have changed it.
        void LateUpdate()
        {
            bool shown = _page != null && _page.activeInHierarchy;
            if (shown && !_pageShown)
                for (int i = 0; i < _tools.Count; i++)
                    Refresh(i);
            _pageShown = shown;
        }

        [Command("Whether the gun stats panel shows")]
        string GunStats() => CommandParser.Format(Shown(_gunStats));

        [Command("Show or hide the gun stats panel (the held gun's stats, DPS, time to kill)")]
        string GunStats(bool on) => Show(_gunStats, on, "Gun stats");

        [Command("Whether the aim path panel shows")]
        string AimPath() => CommandParser.Format(Shown(_aimPath));

        [Command("Show or hide the aim path panel (the crosshair's last 2 s, magnified)")]
        string AimPath(bool on) => Show(_aimPath, on, "Aim path");

        static bool Shown(Behaviour view) => view != null && view.enabled;

        static string Show(Behaviour view, bool on, string name)
        {
            if (view == null)
                return name + ": not in this scene";
            view.enabled = on;
            if (view.TryGetComponent(out Canvas canvas))
                canvas.enabled = on;
            return name + (on ? " shown" : " hidden");
        }

        // The option an answer names (case and spaces ignored), or -1.
        public static int Match(string answer, IReadOnlyList<string> names)
        {
            if (answer == null)
                return -1;
            answer = answer.Trim();
            for (int i = 0; i < names.Count; i++)
                if (string.Equals(answer, names[i], StringComparison.OrdinalIgnoreCase))
                    return i;
            return -1;
        }

        public static string[] Statements(string text)
        {
            string[] parts = text.Split(';', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
                parts[i] = parts[i].Trim();
            return parts;
        }

        void Press(int index)
        {
            if (_registry == null)
                return;
            Tool tool = _tools[index];
            int count = tool.Options.Count;
            if (count == 0)
                return;
            int next = count == 1 ? 0 : (_current[index] + 1) % count;
            CommandResult result = Run(tool.Options[next].Statement);
            if (result.Succeeded)
                _current[index] = next;
            Refresh(index);
            if (_status == null)
                return;
            // A cycling tool's own answer can mislead here (time.scale reads 0 while the menu pauses the game): its option.
            if (!result.Succeeded || (count == 1 && !string.IsNullOrEmpty(result.Message)))
                _status.text = result.Message;
            else
                _status.text = count == 1 ? tool.Label : Caption(index);
        }

        CommandResult Run(string statement)
        {
            CommandResult result = CommandResult.Ok();
            foreach (string part in Statements(statement))
            {
                result = _registry.Execute(part);
                if (!result.Succeeded)
                    break;
            }
            return result;
        }

        void Refresh(int index)
        {
            string state = _tools[index].State;
            if (_registry != null && !string.IsNullOrEmpty(state))
            {
                CommandResult answer = _registry.Execute(state);
                int found = answer.Succeeded ? Match(answer.Message, _names[index]) : -1;
                if (found >= 0)
                    _current[index] = found;
            }
            Label(index);
        }

        void Label(int index)
        {
            Button button = _tools[index].Button;
            if (button == null)
                return;
            var text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                text.text = _names[index].Length > 1 ? Caption(index) : _tools[index].Label;
        }

        string Caption(int index)
        {
            string name = _names[index][_current[index]];
            return $"{_tools[index].Label}: {(string.Equals(name, "on", StringComparison.OrdinalIgnoreCase) ? "ON" : name)}";
        }
    }
}
