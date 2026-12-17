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
using UnityEngine;

namespace TiltBrush
{

    public class FavouriteItemButton : TextOptionButton
    {
        public event Action<FavouriteItemButton> Pressed;

        private Renderer m_IconRenderer;

        public FavouriteEntry Entry { get; private set; }

        public void Initialize(FavouriteEntry entry, string label, Texture2D icon)
        {
            Entry = entry;
            ButtonLabel = label;
            SetDescriptionText(label);

            if (m_IconRenderer == null)
            {
                Transform background = transform.Find("Background");
                if (background != null)
                {
                    m_IconRenderer = background.GetComponent<Renderer>();
                }
            }
            if (m_IconRenderer != null)
            {
                Material material = m_IconRenderer.material;
                if (material != null)
                {
                    material.mainTexture = icon;
                    if (material.HasProperty("_MainTex"))
                    {
                        material.SetTexture("_MainTex", icon);
                    }
                }
            }
        }

        public void ConfigureForCommand(FavouriteEntry entry)
        {
            m_Command = (SketchControlsScript.GlobalCommands)entry.m_Command;
            m_CommandParam = entry.m_CommandParam;
            m_CommandParam2 = entry.m_CommandParam2;
            m_RequiresPopup = entry.m_RequiresPopup;
            m_CenterPopupOnButton = entry.m_CenterPopupOnButton;
            m_PopupOffset = entry.m_PopupOffset;
            m_PopupText = entry.m_PopupText;
        }

        public void ExecuteOptionCommand()
        {
            base.OnButtonPressed();
        }

        override protected void OnButtonPressed()
        {
            Pressed?.Invoke(this);
        }
    }

} // namespace TiltBrush
