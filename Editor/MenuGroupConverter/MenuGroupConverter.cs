#if MODULAR_AVATAR_INSTALLED
using System;
using Kanameliser.Editor.MAMaterialHelper.Common;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Kanameliser.EditorPlus
{
    /// <summary>
    /// Swaps an MA Menu Item that opens its child objects as a submenu for an MA Menu Group, which lists the same
    /// children directly in the parent menu, and back. Both components read the menu items under their object (or under
    /// the object they point to), so the children stay as they are and only the component on the object changes.
    /// Settings the other component has no place for, such as the submenu's icon, label and parameter, are dropped.
    /// </summary>
    internal static class MenuGroupConverter
    {
        // In the same "Kanameliser Editor Plus" submenu as the Component Copier entries of the component header
        private const string ToGroupMenu =
            "CONTEXT/ModularAvatarMenuItem/Kanameliser Editor Plus/Convert to MA Menu Group";

        private const string ToSubmenuMenu =
            "CONTEXT/ModularAvatarMenuGroup/Kanameliser Editor Plus/Convert to MA Menu Item (Submenu)";

        // With several objects in the Inspector an item runs once for each of them, so the ones it does not fit are
        // skipped instead of relying on the check of the first one
        [MenuItem(ToGroupMenu)]
        private static void ConvertToGroupMenu(MenuCommand command)
        {
            if (command.context is ModularAvatarMenuItem item && CanConvertToGroup(item)) ConvertToGroup(item);
        }

        [MenuItem(ToGroupMenu, true)]
        private static bool ValidateConvertToGroupMenu(MenuCommand command) =>
            command.context is ModularAvatarMenuItem item && CanConvertToGroup(item);

        [MenuItem(ToSubmenuMenu)]
        private static void ConvertToSubmenuMenu(MenuCommand command)
        {
            if (command.context is ModularAvatarMenuGroup group && CanConvertToSubmenu(group)) ConvertToSubmenu(group);
        }

        [MenuItem(ToSubmenuMenu, true)]
        private static bool ValidateConvertToSubmenuMenu(MenuCommand command) =>
            command.context is ModularAvatarMenuGroup group && CanConvertToSubmenu(group);

        /// <summary>
        /// Only a submenu of child objects has a Menu Group counterpart: a submenu that shows a menu asset has no
        /// children to list, and the other control types open no menu. An object that already has the other component
        /// is left alone, since MA reads a single one of them per object.
        /// </summary>
        internal static bool CanConvertToGroup(ModularAvatarMenuItem item) =>
            CanReplace(item) && IsSubmenu(item) && item.MenuSource == SubmenuSource.Children &&
            !item.TryGetComponent<ModularAvatarMenuGroup>(out _);

        internal static bool CanConvertToSubmenu(ModularAvatarMenuGroup group) =>
            CanReplace(group) && !group.TryGetComponent<ModularAvatarMenuItem>(out _);

        /// <summary>
        /// Replaces the Menu Item with a Menu Group over the same children.
        /// </summary>
        internal static ModularAvatarMenuGroup ConvertToGroup(ModularAvatarMenuItem item)
        {
            Undo.SetCurrentGroupName("Convert to MA Menu Group");
            var group = Undo.AddComponent<ModularAvatarMenuGroup>(item.gameObject);
            group.targetObject = item.menuSource_otherObjectChildren;
            Replace(item, group);
            return group;
        }

        /// <summary>
        /// Replaces the Menu Group with a Menu Item that opens the same children as a submenu. The item gets the settings
        /// of one added from the Inspector, so its label is empty and the menu shows the object's name.
        /// </summary>
        internal static ModularAvatarMenuItem ConvertToSubmenu(ModularAvatarMenuGroup group)
        {
            Undo.SetCurrentGroupName("Convert to MA Menu Item (Submenu)");
            var item = Undo.AddComponent<ModularAvatarMenuItem>(group.gameObject);
            ModularAvatarIntegration.ConfigureMenuItemAsSubmenu(item, group.gameObject.name);
            item.menuSource_otherObjectChildren = group.targetObject;
            Replace(group, item);
            return item;
        }

        private static bool IsSubmenu(ModularAvatarMenuItem item)
        {
            try
            {
                return item.PortableControl.Type == PortableControlType.SubMenu;
            }
            catch (ArgumentOutOfRangeException)
            {
                // A Menu Item a script added without settings has a control type MA has no name for
                return false;
            }
        }

        // A Prefab asset seen from the Project window cannot be changed with Undo; it is converted in Prefab Mode instead
        private static bool CanReplace(Component component) => !EditorUtility.IsPersistent(component);

        /// <summary>
        /// Removes the old component and moves the new one to its place in the component list, so the Inspector reads
        /// as before. In a Prefab instance a component added on the instance cannot move above the Prefab's own ones and
        /// stays below them.
        /// </summary>
        private static void Replace(MonoBehaviour old, MonoBehaviour replacement)
        {
            var index = Array.IndexOf(old.GetComponents<Component>(), old);
            replacement.enabled = old.enabled;
            Undo.DestroyObjectImmediate(old);

            while (Array.IndexOf(replacement.GetComponents<Component>(), replacement) > index &&
                   ComponentUtility.MoveComponentUp(replacement))
            {
            }
        }
    }
}
#endif
