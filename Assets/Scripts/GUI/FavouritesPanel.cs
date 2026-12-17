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

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TiltBrush
{

    public class FavouritesPanel : BasePanel
    {
        [SerializeField] private FavouriteItemButton m_ItemButtonPrefab;
        [SerializeField] private FavouritesEditButton m_EditButtonPrefab;

        private const int kColumns = 3;
        private const float kItemSpacingX = 0.43f;
        private const float kItemSpacingY = 0.16f;
        private const float kItemScale = 0.45f;
        private const float kEditButtonY = 0.62f;
        private const float kItemsStartY = 0.42f;
        private const float kButtonZ = 0.05f;

        private FavouritesEditButton m_EditButton;
        private readonly List<FavouriteItemButton> m_ItemButtons = new List<FavouriteItemButton>();
        private bool m_Initialized;

        public bool EditMode { get { return FavouritesManager.Instance.EditMode; } }

        public override void InitPanel()
        {
            base.InitPanel();
            if (m_Initialized)
            {
                return;
            }
            m_Initialized = true;

            FavouritesManager.Instance.Initialize();
            FavouritesManager.Instance.FavouritesChanged += OnFavouritesChanged;
            if (BrushCatalog.m_Instance != null)
            {
                BrushCatalog.m_Instance.BrushCatalogChanged += OnBrushCatalogChanged;
            }

            CreateEditButton();
            RefreshItems();
        }

        private void CreateEditButton()
        {
            if (m_EditButtonPrefab == null)
            {
                Debug.LogWarning("FavouritesPanel: m_EditButtonPrefab is not set.");
                return;
            }
            m_EditButton = Instantiate(m_EditButtonPrefab, transform, false);
            m_EditButton.name = "FavouritesEditButton";
            m_EditButton.transform.localPosition = new Vector3(0, kEditButtonY, kButtonZ);
            m_EditButton.transform.localRotation = Quaternion.identity;
            m_EditButton.transform.localScale = Vector3.one * 0.55f;
            m_EditButton.RefreshTransformBase();
            m_EditButton.EditModeChanged += OnEditModeChanged;
            m_EditButton.SetEditMode(FavouritesManager.Instance.EditMode);
            m_EditButton.ButtonLabel = FavouritesManager.Instance.EditMode ? "Edit: On" : "Edit";
        }

        private void OnEditModeChanged(bool enabled)
        {
            FavouritesManager.Instance.SetEditMode(enabled);
            if (m_EditButton != null)
            {
                m_EditButton.ButtonLabel = enabled ? "Edit: On" : "Edit";
            }
            RefreshItems();
        }

        private void OnFavouritesChanged()
        {
            RefreshItems();
        }

        private void OnBrushCatalogChanged()
        {
            RefreshItems();
        }

        private void RefreshItems()
        {
            foreach (FavouriteItemButton button in m_ItemButtons)
            {
                if (button != null)
                {
                    button.gameObject.SetActive(false);
                    Destroy(button.gameObject);
                }
            }
            m_ItemButtons.Clear();

            if (m_ItemButtonPrefab == null || FavouritesManager.Instance == null)
            {
                return;
            }

            IReadOnlyList<FavouriteEntry> favourites = FavouritesManager.Instance.Favourites;
            for (int i = 0; i < favourites.Count; ++i)
            {
                FavouriteEntry entry = favourites[i];
                GetDisplayInfo(entry, out string label, out Texture2D icon);

                FavouriteItemButton button = Instantiate(m_ItemButtonPrefab, transform, false);
                button.name = "Favourite_" + entry.m_Type + "_" + entry.m_Id;
                int column = i % kColumns;
                int row = i / kColumns;
                float x = (column - (kColumns - 1) * 0.5f) * kItemSpacingX;
                float y = kItemsStartY - row * kItemSpacingY;
                button.transform.localPosition = new Vector3(x, y, kButtonZ);
                button.transform.localRotation = Quaternion.identity;
                button.transform.localScale = Vector3.one * kItemScale;
                button.RefreshTransformBase();
                button.Initialize(entry, label, icon);
                button.Pressed += OnItemPressed;
                m_ItemButtons.Add(button);
            }
        }

        private void OnItemPressed(FavouriteItemButton button)
        {
            if (button == null || button.Entry == null)
            {
                return;
            }
            FavouriteEntry entry = button.Entry;
            if (FavouritesManager.Instance.EditMode)
            {
                FavouritesManager.Instance.Remove(entry);
                return;
            }

            switch (entry.m_Type)
            {
                case FavouritesManager.kBrushType:
                    FavouritesManager.Instance.ActivateBrush(entry);
                    break;
                case FavouritesManager.kToolType:
                    FavouritesManager.Instance.ActivateTool(entry);
                    break;
                case FavouritesManager.kCommandType:
                    button.ConfigureForCommand(entry);
                    button.ExecuteOptionCommand();
                    break;
                case FavouritesManager.kPanelType:
                    FavouritesManager.Instance.ActivatePanel(entry, button.transform);
                    break;
            }
        }

        private void GetDisplayInfo(FavouriteEntry entry, out string label, out Texture2D icon)
        {
            label = string.IsNullOrEmpty(entry.m_Label) ? entry.m_Id : entry.m_Label;
            icon = null;

            if (entry.m_Type == FavouritesManager.kBrushType)
            {
                if (BrushCatalog.m_Instance != null)
                {
                    IEnumerable<BrushDescriptor> allBrushes = BrushCatalog.m_Instance.AllBrushes;
                    if (allBrushes != null)
                    {
                        BrushDescriptor brush = allBrushes.FirstOrDefault(
                            b => b != null && b.DurableName == entry.m_Id);
                        if (brush != null)
                        {
                            label = brush.Description;
                            icon = brush.m_ButtonTexture;
                        }
                    }
                }
            }
            else if (entry.m_Type == FavouritesManager.kToolType)
            {
                if (int.TryParse(entry.m_Id, out int toolId))
                {
                    BaseTool.ToolType toolType = (BaseTool.ToolType)toolId;
                    ToolButton[] toolButtons = FindObjectsByType<ToolButton>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    ToolButton match = toolButtons.FirstOrDefault(b => b != null && b.ToolType == toolType);
                    if (match != null)
                    {
                        label = match.Description;
                        icon = match.ButtonTexture;
                    }
                    else
                    {
                        label = toolType.ToString();
                    }
                }
            }
            else if (entry.m_Type == FavouritesManager.kCommandType)
            {
                OptionButton[] optionButtons = FindObjectsByType<OptionButton>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                OptionButton match = optionButtons.FirstOrDefault(b =>
                    b != null &&
                    (int)b.m_Command == entry.m_Command &&
                    b.m_CommandParam == entry.m_CommandParam &&
                    b.m_CommandParam2 == entry.m_CommandParam2 &&
                    IsInLabsPanel(b));
                if (match != null)
                {
                    label = match.Description;
                    icon = match.ButtonTexture;
                }
            }
            else if (entry.m_Type == FavouritesManager.kPanelType)
            {
                if (int.TryParse(entry.m_Id, out int panelId))
                {
                    PanelButton[] panelButtons = FindObjectsByType<PanelButton>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    PanelButton match = panelButtons.FirstOrDefault(b =>
                        b != null &&
                        (int)b.m_Type == panelId &&
                        b.m_Type != BasePanel.PanelType.Favourites &&
                        IsInLabsPanel(b));
                    if (match != null)
                    {
                        label = match.Description;
                        icon = match.ButtonTexture;
                    }
                }
            }
        }

        private static bool IsInLabsPanel(Component component)
        {
            if (component == null || component.GetComponentInParent<PopUpWindow>() != null)
            {
                return false;
            }
            BasePanel panel = component.GetComponentInParent<BasePanel>();
            return panel != null && (panel.Type == BasePanel.PanelType.Labs ||
                panel.Type == BasePanel.PanelType.LabsMobile);
        }
    }

} // namespace TiltBrush
