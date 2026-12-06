using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

#if MODULAR_AVATAR_INSTALLED
using System.Reflection;
using nadena.dev.modular_avatar.core;
#endif

namespace Kanameliser.Editor.MAMaterialHelper.Common
{
    /// <summary>
    /// Unified integration layer for Modular Avatar functionality
    /// Combines detection, reflection-based operations, and high-level component creation
    /// </summary>
    public static class ModularAvatarIntegration
    {
        #region Parameter Management

        /// <summary>
        /// Determines the parameter name to use for a Color Menu
        /// If the Color Menu already has child MenuItems, uses the most common parameter
        /// Otherwise, generates a unique parameter name for the avatar
        /// </summary>
        /// <param name="colorMenu">The color menu Transform to check</param>
        /// <param name="targetRoot">The target GameObject (will traverse up to find the actual avatar root)</param>
        /// <param name="baseParameterName">The base parameter name</param>
        /// <returns>The parameter name to use for new items in this Color Menu</returns>
        public static string DetermineParameterNameForColorMenu(Transform colorMenu, GameObject targetRoot, string baseParameterName)
        {
#if MODULAR_AVATAR_INSTALLED
            // Check existing MenuItems in this Color Menu
            var parameterCounts = new Dictionary<string, int>();

            foreach (Transform child in colorMenu)
            {
                var menuItem = child.GetComponent<ModularAvatarMenuItem>();
                if (menuItem != null && !string.IsNullOrEmpty(menuItem.PortableControl.Parameter))
                {
                    string param = menuItem.PortableControl.Parameter;
                    if (!parameterCounts.ContainsKey(param))
                    {
                        parameterCounts[param] = 0;
                    }
                    parameterCounts[param]++;
                }
            }

            // If there are existing parameters, use the most common one
            if (parameterCounts.Count > 0)
            {
                return parameterCounts.OrderByDescending(kvp => kvp.Value).First().Key;
            }

            // No existing parameters, generate a unique one for the avatar
            return DetermineUniqueParameterName(targetRoot, baseParameterName);
#else
            return baseParameterName;
#endif
        }

        /// <summary>
        /// Determines a unique parameter name for menu items in the avatar
        /// </summary>
        /// <param name="targetRoot">The target GameObject (will traverse up to find the actual avatar root)</param>
        /// <param name="baseParameterName">The base parameter name</param>
        /// <returns>A unique parameter name that is not already in use</returns>
        public static string DetermineUniqueParameterName(GameObject targetRoot, string baseParameterName)
        {
#if MODULAR_AVATAR_INSTALLED
            // Find the actual avatar root by traversing up the hierarchy
            Transform current = targetRoot.transform;
            while (current.parent != null)
            {
                current = current.parent;
            }
            GameObject avatarRoot = current.gameObject;

            var existingParameters = new HashSet<string>();

            // Search all ModularAvatarMenuItem components in the avatar hierarchy
            var menuItems = avatarRoot.GetComponentsInChildren<ModularAvatarMenuItem>(true);
            foreach (var item in menuItems)
            {
                if (!string.IsNullOrEmpty(item.PortableControl.Parameter))
                {
                    existingParameters.Add(item.PortableControl.Parameter);
                }
            }

            // If base name is not in use, return it
            if (!existingParameters.Contains(baseParameterName))
            {
                return baseParameterName;
            }

            // Otherwise, append a number to make it unique
            int counter = 2;
            while (existingParameters.Contains($"{baseParameterName}{counter}"))
            {
                counter++;
            }

            return $"{baseParameterName}{counter}";
#else
            return baseParameterName;
#endif
        }

        #endregion

        #region Detection & Availability

#if MODULAR_AVATAR_INSTALLED
        private const string MODULAR_AVATAR_ASSEMBLY = "nadena.dev.modular-avatar.core";

        /// <summary>
        /// Returns true if Modular Avatar package is available
        /// </summary>
        public static bool IsAvailable => true;

        /// <summary>
        /// Checks if Modular Avatar runtime components are accessible
        /// </summary>
        public static bool HasRequiredComponents => true;

        /// <summary>
        /// Checks if the Modular Avatar assembly is loaded (runtime check)
        /// </summary>
        public static bool IsAssemblyLoaded()
        {
            try
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                return assemblies.Any(a => a.GetName().Name == MODULAR_AVATAR_ASSEMBLY);
            }
            catch
            {
                return false;
            }
        }
#else
        public static bool IsAvailable => false;
        public static bool HasRequiredComponents => false;
        public static bool IsAssemblyLoaded() => false;
#endif

        /// <summary>
        /// Indicates if the integration layer is ready for use
        /// </summary>
        public static bool IsReady => IsAvailable;

        #endregion

        #region Reflection Utilities

#if MODULAR_AVATAR_INSTALLED
        private static MethodInfo initSettingsMethod;
        private static bool initSettingsMethodLookupCompleted;

        /// <summary>
        /// Calls InitSettings on a ModularAvatarMenuItem using reflection for safety
        /// </summary>
        private static bool TryInitializeMenuItem(ModularAvatarMenuItem menuItem)
        {
            try
            {
                if (!initSettingsMethodLookupCompleted)
                {
                    initSettingsMethod = typeof(ModularAvatarMenuItem).GetMethod("InitSettings",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    initSettingsMethodLookupCompleted = true;
                }

                if (initSettingsMethod != null)
                {
                    initSettingsMethod.Invoke(menuItem, null);
                    return true;
                }
                else
                {
                    Debug.LogWarning("[MA Material Helper] InitSettings method not found, using fallback initialization");
                    return false;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MA Material Helper] Failed to call InitSettings via reflection: {e.Message}");
                return false;
            }
        }

#endif

        #endregion

        #region Component Creation

#if MODULAR_AVATAR_INSTALLED
        /// <summary>
        /// Creates a Color Menu GameObject with required components
        /// </summary>
        public static GameObject CreateColorMenu(GameObject parent, string menuName)
        {
            var colorMenu = new GameObject(menuName);
            colorMenu.transform.SetParent(parent.transform, false);

            // Register the created GameObject with Undo system
            Undo.RegisterCreatedObjectUndo(colorMenu, "Create Color Menu");

            // Add Menu Installer
            var menuInstaller = Undo.AddComponent<ModularAvatarMenuInstaller>(colorMenu);

            // Add Menu Item
            var menuItem = Undo.AddComponent<ModularAvatarMenuItem>(colorMenu);
            ConfigureMenuItemAsSubmenu(menuItem, menuName);

            return colorMenu;
        }

        /// <summary>
        /// Creates a color variation GameObject with a Menu Item toggle only
        /// </summary>
        public static GameObject CreateMenuToggleVariation(Transform parent, string name, int colorNumber, string gameObjectName, string parameterName)
        {
            var colorVariation = new GameObject(name);
            colorVariation.transform.SetParent(parent, false);

            // Register the created GameObject with Undo system
            Undo.RegisterCreatedObjectUndo(colorVariation, "Create Color Variation");

            // Add Menu Item component
            var menuItem = Undo.AddComponent<ModularAvatarMenuItem>(colorVariation);
            ConfigureMenuItemAsToggle(menuItem, name, colorNumber, gameObjectName, parameterName);

            return colorVariation;
        }

        /// <summary>
        /// Sets up the Material Swap component
        /// </summary>
        public static void SetupMaterialSwap(GameObject swapObject, GameObject rootObject, List<(Material from, Material to)> swaps)
        {
            var materialSwap = swapObject.GetComponent<ModularAvatarMaterialSwap>();
            if (materialSwap == null) return;

            // Record the object before modifying it
            Undo.RecordObject(materialSwap, "Setup Material Swap");

            // Set root reference
            materialSwap.Root.Set(rootObject);

            // Set swaps
            materialSwap.Swaps.Clear();
            foreach (var (from, to) in swaps)
            {
                materialSwap.Swaps.Add(new MatSwap { From = from, To = to });
            }
        }

        /// <summary>
        /// Adds a Material Swap component directly to the specified GameObject
        /// </summary>
        public static ModularAvatarMaterialSwap AddMaterialSwapComponentToObject(GameObject colorVariation, GameObject targetObject, List<(Material from, Material to)> swaps)
        {
            // Add Material Swap component directly to the colorVariation object
            var materialSwap = Undo.AddComponent<ModularAvatarMaterialSwap>(colorVariation);

            // Set target object reference
            materialSwap.Root.Set(targetObject);

            // Set swaps
            materialSwap.Swaps.Clear();
            foreach (var (from, to) in swaps)
            {
                materialSwap.Swaps.Add(new MatSwap { From = from, To = to });
            }

            return materialSwap;
        }
#else
        public static GameObject CreateColorMenu(GameObject parent, string menuName)
        {
            throw new InvalidOperationException("Modular Avatar is not available");
        }

        public static GameObject CreateMenuToggleVariation(Transform parent, string name, int colorNumber, string gameObjectName, string parameterName)
        {
            throw new InvalidOperationException("Modular Avatar is not available");
        }

        public static void SetupMaterialSwap(GameObject swapObject, GameObject rootObject, List<(Material from, Material to)> swaps)
        {
            throw new InvalidOperationException("Modular Avatar is not available");
        }

        public static object AddMaterialSwapComponentToObject(GameObject colorVariation, GameObject targetObject, List<(Material from, Material to)> swaps)
        {
            throw new InvalidOperationException("Modular Avatar is not available");
        }
#endif

        #endregion

        #region Default Item and Parameter Bit Width

        /// <summary>
        /// Makes a color item the menu's default. With an automatic value, Modular Avatar gives the default
        /// item the parameter's default value (0), so the item selects the base color.
        /// </summary>
        internal static void MarkAsDefaultItem(GameObject colorVariation)
        {
#if MODULAR_AVATAR_INSTALLED
            var menuItem = colorVariation.GetComponent<ModularAvatarMenuItem>();
            if (menuItem != null) menuItem.isDefault = true;
#endif
        }

        /// <summary>True when the installed Modular Avatar (1.19+) can sync an Int parameter with fewer bits.</summary>
        internal static bool SupportsParameterBitWidth
        {
            get
            {
#if MODULAR_AVATAR_INSTALLED && KEP_MA_PARAMETER_BIT_WIDTH
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// Declares the color menu's parameter on an MA Parameters component of the menu as a saved, synced
        /// Int of <paramref name="bitWidth"/> bits. No-op when Modular Avatar cannot set a bit width.
        /// </summary>
        internal static void DeclareParameterBitWidth(GameObject colorMenu, string parameterName, int bitWidth)
        {
#if MODULAR_AVATAR_INSTALLED && KEP_MA_PARAMETER_BIT_WIDTH
            var parameters = colorMenu.GetComponent<ModularAvatarParameters>();
            if (parameters == null)
            {
                parameters = Undo.AddComponent<ModularAvatarParameters>(colorMenu);
            }
            else
            {
                Undo.RecordObject(parameters, "Declare Parameter Bit Width");
            }

            parameters.parameters.Add(new ParameterConfig
            {
                nameOrPrefix = parameterName,
                syncType = ParameterSyncType.Int,
                bitWidth = bitWidth,
                saved = true,
                defaultValue = 0,
            });
#endif
        }

        /// <summary>
        /// Raises the bit width declared for <paramref name="parameterName"/> on the color menu when its
        /// items no longer fit, e.g. after colors were added to a menu created with a reduced bit width.
        /// Modular Avatar assigns out-of-range values without any warning, so this must not be left to the
        /// user. No-op when no bit width is declared.
        /// </summary>
        internal static void EnsureParameterBitWidthFits(Transform colorMenu, string parameterName)
        {
#if MODULAR_AVATAR_INSTALLED && KEP_MA_PARAMETER_BIT_WIDTH
            if (colorMenu == null) return;
            var parameters = colorMenu.GetComponent<ModularAvatarParameters>();
            if (parameters == null) return;

            int index = parameters.parameters.FindIndex(p =>
                !p.isPrefix && p.nameOrPrefix == parameterName && p.syncType == ParameterSyncType.Int && p.bitWidth > 0);
            if (index < 0) return;

            int itemCount = 0;
            bool hasDefaultItem = false;
            foreach (Transform child in colorMenu)
            {
                var menuItem = child.GetComponent<ModularAvatarMenuItem>();
                if (menuItem == null || menuItem.PortableControl.Parameter != parameterName) continue;
                itemCount++;
                hasDefaultItem |= menuItem.isDefault;
            }

            int valueCount = ParameterBitWidth.ValueCount(itemCount, hasDefaultItem);
            var config = parameters.parameters[index];
            int required = Math.Min(ParameterBitWidth.RequiredIntBits(valueCount), ParameterBitWidth.MaxIntBits);
            if (required <= config.bitWidth) return;

            Undo.RecordObject(parameters, "Raise Parameter Bit Width");
            int previous = config.bitWidth;
            config.bitWidth = required;
            parameters.parameters[index] = config;
            Debug.Log($"[MA Material Helper] Raised the bit width of '{parameterName}' from {previous} to {required} bits to fit {valueCount} values", parameters);
#endif
        }

        #endregion

        /// <summary>
        /// Configures a MenuItem as a toggle (public access for generators)
        /// </summary>
        public static void ConfigureMenuItemAsToggle(object menuItem, string name, int colorNumber, string gameObjectName, string parameterName)
        {
#if MODULAR_AVATAR_INSTALLED
            if (menuItem is ModularAvatarMenuItem item)
            {
                ConfigureMenuItemAsToggle(item, name, colorNumber, gameObjectName, parameterName);
            }
#endif
        }

        #region Private Helpers

#if MODULAR_AVATAR_INSTALLED
        /// <summary>
        /// Configures a MenuItem as a submenu using InitSettings + custom overrides
        /// </summary>
        internal static void ConfigureMenuItemAsSubmenu(ModularAvatarMenuItem menuItem, string name)
        {
            // Try to use InitSettings first for proper initialization
            bool initSuccess = TryInitializeMenuItem(menuItem);

            if (!initSuccess)
            {
                // Fallback manual initialization
                menuItem.PortableControl.Type = PortableControlType.Toggle;
                menuItem.PortableControl.Value = 1;
                menuItem.PortableControl.Parameter = "";
                menuItem.PortableControl.Icon = null;
                menuItem.isSaved = true;
                menuItem.isSynced = true;
                menuItem.isDefault = false;
                menuItem.automaticValue = true;
            }

            // Override specific settings for submenu
            menuItem.label = "";
            menuItem.PortableControl.Type = PortableControlType.SubMenu;
            SetSubmenuSource(menuItem);
        }

        /// <summary>
        /// Configures a MenuItem as a toggle using InitSettings + custom overrides
        /// </summary>
        private static void ConfigureMenuItemAsToggle(ModularAvatarMenuItem menuItem, string name, int colorNumber, string gameObjectName, string parameterName)
        {
            // Try to use InitSettings first for proper initialization
            bool initSuccess = TryInitializeMenuItem(menuItem);

            if (!initSuccess)
            {
                // Fallback manual initialization
                menuItem.PortableControl.Type = PortableControlType.Toggle;
                menuItem.PortableControl.Value = 1;
                menuItem.PortableControl.Parameter = "";
                menuItem.PortableControl.Icon = null;
                menuItem.isSaved = true;
                menuItem.isSynced = true;
                menuItem.isDefault = false;
                menuItem.automaticValue = true;
            }

            // Override specific settings for toggle
            menuItem.label = "";
            menuItem.PortableControl.Type = PortableControlType.Toggle;
            menuItem.PortableControl.Parameter = parameterName;
            menuItem.PortableControl.Value = colorNumber;
            menuItem.automaticValue = true;
        }

        /// <summary>
        /// Sets the MenuSource to Children for submenu configuration
        /// </summary>
        private static void SetSubmenuSource(ModularAvatarMenuItem menuItem)
        {
            menuItem.MenuSource = SubmenuSource.Children;
        }
#endif

        #endregion
    }
}
