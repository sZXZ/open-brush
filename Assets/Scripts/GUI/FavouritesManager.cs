// Copyright 2026 The Open Brush Authors
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TiltBrush
{

    [Serializable]
    public class FavouriteEntry
    {
        public string m_Type;
        public string m_Id;
        public string m_Label;
        public int m_Command;
        public int m_CommandParam = -1;
        public int m_CommandParam2 = -1;
        public bool m_RequiresPopup;
        public bool m_CenterPopupOnButton;
        public Vector3 m_PopupOffset;
        public string m_PopupText;
    }

    /// <summary>
    /// Stores the user's favourite brushes, tools and Labs commands and persists them
    /// to a json file in the Open Brush user directory.
    /// </summary>
    public class FavouritesManager
    {
        public const string kBrushType = "brush";
        public const string kToolType = "tool";
        public const string kCommandType = "command";
        public const string kPanelType = "panel";

        private const string kFileName = "Favourites.json";

        [Serializable]
        private class FavouriteListData
        {
            public List<FavouriteEntry> m_Favourites = new List<FavouriteEntry>();
        }

        private static FavouritesManager s_Instance;
        public static FavouritesManager Instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = new FavouritesManager();
                }
                return s_Instance;
            }
        }

        public event Action FavouritesChanged;

        private readonly List<FavouriteEntry> m_Favourites = new List<FavouriteEntry>();
        private bool m_Loaded;
        private bool m_EditMode;

        public bool EditMode { get { return m_EditMode; } }
        public IReadOnlyList<FavouriteEntry> Favourites { get { return m_Favourites; } }

        public static string FilePath
        {
            get
            {
                string userPath = App.UserPath();
                return string.IsNullOrEmpty(userPath) ? null : Path.Combine(userPath, kFileName);
            }
        }

#pragma warning disable 0414
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_Instance = null;
        }
#pragma warning restore 0414

        public void Initialize()
        {
            if (m_Loaded)
            {
                return;
            }
            Load();
        }

        public void Load()
        {
            m_Loaded = true;
            m_Favourites.Clear();
            try
            {
                string path = FilePath;
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    FavouriteListData data = JsonUtility.FromJson<FavouriteListData>(json);
                    if (data != null && data.m_Favourites != null)
                    {
                        foreach (FavouriteEntry entry in data.m_Favourites)
                        {
                            if (IsSupportedEntry(entry) && !Contains(entry))
                            {
                                m_Favourites.Add(entry);
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                m_Favourites.Clear();
            }
            FavouritesChanged?.Invoke();
        }

        public void Save()
        {
            try
            {
                string path = FilePath;
                if (string.IsNullOrEmpty(path))
                {
                    return;
                }
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                FavouriteListData data = new FavouriteListData();
                data.m_Favourites.AddRange(m_Favourites);
                File.WriteAllText(path, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public void SetEditMode(bool enabled)
        {
            if (m_EditMode == enabled)
            {
                return;
            }
            m_EditMode = enabled;
            if (!enabled)
            {
                Save();
            }
        }

        public bool Contains(FavouriteEntry entry)
        {
            string key = KeyFor(entry);
            return m_Favourites.Any(f => KeyFor(f) == key);
        }

        public void Remove(FavouriteEntry entry)
        {
            string key = KeyFor(entry);
            int removed = m_Favourites.RemoveAll(f => KeyFor(f) == key);
            if (removed > 0)
            {
                FavouritesChanged?.Invoke();
            }
        }

        private bool Add(FavouriteEntry entry)
        {
            if (entry == null || Contains(entry))
            {
                return false;
            }
            m_Favourites.Add(entry);
            FavouritesChanged?.Invoke();
            return true;
        }

        public void NotifyBrushSelected(BrushDescriptor brush)
        {
            if (!m_EditMode || brush == null)
            {
                return;
            }
            Add(new FavouriteEntry
            {
                m_Type = kBrushType,
                m_Id = brush.DurableName,
                m_Label = brush.Description
            });
        }

        public void NotifyToolSelected(BaseTool.ToolType toolType)
        {
            if (!m_EditMode)
            {
                return;
            }
            Add(new FavouriteEntry
            {
                m_Type = kToolType,
                m_Id = ((int)toolType).ToString(),
                m_Label = toolType.ToString()
            });
        }

        public void NotifyLabsFeature(OptionButton button)
        {
            if (!m_EditMode || button == null || !IsLabsPanelButton(button))
            {
                return;
            }
            Add(new FavouriteEntry
            {
                m_Type = kCommandType,
                m_Id = CommandId(button.m_Command, button.m_CommandParam, button.m_CommandParam2),
                m_Label = button.Description,
                m_Command = (int)button.m_Command,
                m_CommandParam = button.m_CommandParam,
                m_CommandParam2 = button.m_CommandParam2,
                m_RequiresPopup = button.RequiresPopup,
                m_CenterPopupOnButton = button.CenterPopupOnButton,
                m_PopupOffset = button.PopupOffset,
                m_PopupText = button.PopupText
            });
        }

        public void NotifyLabsPanelFeature(PanelButton button)
        {
            if (!m_EditMode || button == null ||
                button.m_Type == BasePanel.PanelType.Favourites ||
                !IsLabsPanelButton(button))
            {
                return;
            }
            Add(new FavouriteEntry
            {
                m_Type = kPanelType,
                m_Id = ((int)button.m_Type).ToString(),
                m_Label = button.Description
            });
        }

        public void ActivateBrush(FavouriteEntry entry)
        {
            if (entry == null || BrushCatalog.m_Instance == null)
            {
                return;
            }
            IEnumerable<BrushDescriptor> allBrushes = BrushCatalog.m_Instance.AllBrushes;
            if (allBrushes == null)
            {
                return;
            }
            BrushDescriptor brush = allBrushes.FirstOrDefault(
                b => b != null && b.DurableName == entry.m_Id);
            if (brush != null && BrushController.m_Instance != null)
            {
                BrushController.m_Instance.SetActiveBrush(brush);
            }
        }

        public void ActivateTool(FavouriteEntry entry)
        {
            if (entry == null || SketchSurfacePanel.m_Instance == null)
            {
                return;
            }
            if (int.TryParse(entry.m_Id, out int toolType))
            {
                SketchSurfacePanel.m_Instance.EnableSpecificTool((BaseTool.ToolType)toolType);
            }
        }

        public void ActivatePanel(FavouriteEntry entry, Transform anchor)
        {
            if (entry == null || anchor == null || SketchControlsScript.m_Instance == null)
            {
                return;
            }
            if (!int.TryParse(entry.m_Id, out int panelType))
            {
                return;
            }
            BasePanel.PanelType type = (BasePanel.PanelType)panelType;
            if (type == BasePanel.PanelType.Favourites)
            {
                return;
            }
            SketchControlsScript.m_Instance.OpenPanelOfType(
                type, TrTransform.FromTransform(anchor));
        }

        private static bool IsLabsPanelButton(Component component)
        {
            if (component == null || component.GetComponentInParent<PopUpWindow>() != null)
            {
                return false;
            }
            BasePanel panel = component.GetComponentInParent<BasePanel>();
            return panel != null && (panel.Type == BasePanel.PanelType.Labs ||
                panel.Type == BasePanel.PanelType.LabsMobile);
        }

        private static bool IsSupportedEntry(FavouriteEntry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.m_Type) ||
                string.IsNullOrEmpty(entry.m_Id))
            {
                return false;
            }
            switch (entry.m_Type)
            {
                case kBrushType:
                case kCommandType:
                    return true;
                case kToolType:
                case kPanelType:
                    return int.TryParse(entry.m_Id, out _);
                default:
                    return false;
            }
        }

        private static string CommandId(SketchControlsScript.GlobalCommands command, int param1, int param2)
        {
            return string.Format("{0}:{1}:{2}", (int)command, param1, param2);
        }

        private static string KeyFor(FavouriteEntry entry)
        {
            if (entry == null)
            {
                return string.Empty;
            }
            if (entry.m_Type == kCommandType)
            {
                return entry.m_Type + ":" + entry.m_Command + ":" +
                    entry.m_CommandParam + ":" + entry.m_CommandParam2;
            }
            return entry.m_Type + ":" + entry.m_Id;
        }
    }

} // namespace TiltBrush
