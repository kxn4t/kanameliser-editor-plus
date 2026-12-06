#if MODULAR_AVATAR_INSTALLED
using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kanameliser.EditorPlus.Tests
{
    public class MenuGroupConverterTests
    {
        private const string TempFolderName = "__MenuGroupConverterTests";
        private const string TempFolder = "Assets/" + TempFolderName;

        private readonly List<GameObject> _sceneObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var gameObject in _sceneObjects.Where(x => x != null)) Object.DestroyImmediate(gameObject);
            _sceneObjects.Clear();
            if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder);
        }

        [Test]
        public void ConvertToGroup_ReplacesSubmenuAndKeepsChildren()
        {
            var menu = CreateGameObject("Menu");
            var child = CreateGameObject("Child", menu);
            AddSubmenu(menu);

            var group = MenuGroupConverter.ConvertToGroup(menu.GetComponent<ModularAvatarMenuItem>());

            Assert.That(menu.GetComponent<ModularAvatarMenuGroup>(), Is.SameAs(group));
            Assert.That(menu.GetComponent<ModularAvatarMenuItem>(), Is.Null);
            Assert.That(group.targetObject, Is.Null);
            Assert.That(child.transform.parent, Is.SameAs(menu.transform));
        }

        [Test]
        public void ConvertToGroup_CarriesOtherObjectAsTarget()
        {
            var menu = CreateGameObject("Menu");
            var other = CreateGameObject("Other");
            AddSubmenu(menu).menuSource_otherObjectChildren = other;

            var group = MenuGroupConverter.ConvertToGroup(menu.GetComponent<ModularAvatarMenuItem>());

            Assert.That(group.targetObject, Is.SameAs(other));
        }

        [Test]
        public void ConvertToSubmenu_CreatesSubmenuOfChildren()
        {
            var menu = CreateGameObject("Menu");
            var other = CreateGameObject("Other");
            menu.AddComponent<ModularAvatarMenuGroup>().targetObject = other;

            var item = MenuGroupConverter.ConvertToSubmenu(menu.GetComponent<ModularAvatarMenuGroup>());

            Assert.That(menu.GetComponent<ModularAvatarMenuItem>(), Is.SameAs(item));
            Assert.That(menu.GetComponent<ModularAvatarMenuGroup>(), Is.Null);
            Assert.That(item.PortableControl.Type, Is.EqualTo(PortableControlType.SubMenu));
            Assert.That(item.MenuSource, Is.EqualTo(SubmenuSource.Children));
            Assert.That(item.menuSource_otherObjectChildren, Is.SameAs(other));
            Assert.That(item.label, Is.Empty);
            Assert.That(item.PortableControl.Parameter, Is.Empty);
            Assert.That(item.PortableControl.Icon, Is.Null);
        }

        [Test]
        public void Convert_KeepsPlaceInComponentList()
        {
            var menu = CreateGameObject("Menu");
            menu.AddComponent<BoxCollider>();
            AddSubmenu(menu);
            menu.AddComponent<SphereCollider>();

            var group = MenuGroupConverter.ConvertToGroup(menu.GetComponent<ModularAvatarMenuItem>());
            Assert.That(ComponentTypes(menu), Is.EqualTo(new[]
            {
                typeof(Transform), typeof(BoxCollider), typeof(ModularAvatarMenuGroup), typeof(SphereCollider)
            }));

            MenuGroupConverter.ConvertToSubmenu(group);
            Assert.That(ComponentTypes(menu), Is.EqualTo(new[]
            {
                typeof(Transform), typeof(BoxCollider), typeof(ModularAvatarMenuItem), typeof(SphereCollider)
            }));
        }

        [Test]
        public void Convert_UndoRestoresOriginalComponent()
        {
            var menu = CreateGameObject("Menu");
            var item = AddSubmenu(menu);
            item.label = "Outfit";
            menu.AddComponent<SphereCollider>();

            Undo.IncrementCurrentGroup();
            MenuGroupConverter.ConvertToGroup(item);
            Undo.PerformUndo();

            var restored = menu.GetComponent<ModularAvatarMenuItem>();
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.label, Is.EqualTo("Outfit"));
            Assert.That(menu.GetComponent<ModularAvatarMenuGroup>(), Is.Null);
            Assert.That(ComponentTypes(menu), Is.EqualTo(new[]
            {
                typeof(Transform), typeof(ModularAvatarMenuItem), typeof(SphereCollider)
            }));
        }

        [Test]
        public void CanConvertToGroup_OnlySubmenuOfChildren()
        {
            var toggle = AddSubmenu(CreateGameObject("Toggle"));
            toggle.PortableControl.Type = PortableControlType.Toggle;
            var assetSubmenu = AddSubmenu(CreateGameObject("AssetSubmenu"));
            assetSubmenu.MenuSource = SubmenuSource.MenuAsset;

            Assert.That(MenuGroupConverter.CanConvertToGroup(AddSubmenu(CreateGameObject("Submenu"))), Is.True);
            Assert.That(MenuGroupConverter.CanConvertToGroup(toggle), Is.False);
            Assert.That(MenuGroupConverter.CanConvertToGroup(assetSubmenu), Is.False);
        }

        [Test]
        public void CanConvertToGroup_ItemAddedWithoutSettings_ReturnsFalse()
        {
            // Only the control type, which MA does not initialize for a script, is left to decide
            var item = CreateGameObject("Menu").AddComponent<ModularAvatarMenuItem>();
            item.MenuSource = SubmenuSource.Children;

            Assert.That(MenuGroupConverter.CanConvertToGroup(item), Is.False);
        }

        [Test]
        public void CanConvert_ObjectWithBothComponents_ReturnsFalse()
        {
            var menu = CreateGameObject("Menu");
            var item = AddSubmenu(menu);
            var group = menu.AddComponent<ModularAvatarMenuGroup>();

            Assert.That(MenuGroupConverter.CanConvertToGroup(item), Is.False);
            Assert.That(MenuGroupConverter.CanConvertToSubmenu(group), Is.False);
        }

        [Test]
        public void Convert_PrefabInstance_RecordsRemovedAndAddedComponents()
        {
            var source = CreateGameObject("Menu");
            AddSubmenu(source);
            source.AddComponent<SphereCollider>();
            AssetDatabase.CreateFolder("Assets", TempFolderName);
            var asset = PrefabUtility.SaveAsPrefabAsset(source, $"{TempFolder}/Menu.prefab");

            Assert.That(MenuGroupConverter.CanConvertToGroup(asset.GetComponent<ModularAvatarMenuItem>()), Is.False);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            _sceneObjects.Add(instance);
            MenuGroupConverter.ConvertToGroup(instance.GetComponent<ModularAvatarMenuItem>());

            Assert.That(instance.GetComponent<ModularAvatarMenuItem>(), Is.Null);
            Assert.That(PrefabUtility.GetRemovedComponents(instance), Has.Count.EqualTo(1));
            Assert.That(PrefabUtility.GetAddedComponents(instance).Select(x => x.instanceComponent),
                Is.EqualTo(new[] { instance.GetComponent<ModularAvatarMenuGroup>() }));
        }

        private GameObject CreateGameObject(string name, GameObject parent = null)
        {
            var gameObject = new GameObject(name);
            if (parent != null) gameObject.transform.SetParent(parent.transform, false);
            else _sceneObjects.Add(gameObject);
            return gameObject;
        }

        private static ModularAvatarMenuItem AddSubmenu(GameObject gameObject)
        {
            var item = gameObject.AddComponent<ModularAvatarMenuItem>();
            item.PortableControl.Type = PortableControlType.SubMenu;
            item.MenuSource = SubmenuSource.Children;
            return item;
        }

        private static System.Type[] ComponentTypes(GameObject gameObject) =>
            gameObject.GetComponents<Component>().Select(x => x.GetType()).ToArray();
    }
}
#endif
