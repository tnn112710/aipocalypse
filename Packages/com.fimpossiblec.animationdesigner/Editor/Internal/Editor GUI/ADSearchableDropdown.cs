#if UNITY_2019_4_OR_NEWER

using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using System.Collections.Generic;

namespace FimpossibleC.AnimationDesignerInternal
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public class ADSearchableDropdown<T> : AdvancedDropdown where T : class
    {
        public static string ChoosingHelperID = "";
        //public static object ChoosedO = null;
        public static DropElement Selected = null;
        //public static T Choosed = null;
        string title = "Dropdown";

        #region Implementations

        readonly Action<T> onSelected;
        readonly List<DropElement> elementsForMenu = new List<DropElement>();

        public ADSearchableDropdown(List<T> elements, List<string> names, string title) : this(elements, names, title, null) { }

        public ADSearchableDropdown(List<T> elements, List<string> names, string title, Action<T> onSelected) : base(new AdvancedDropdownState())
        {
            this.title = title;
            this.onSelected = onSelected ?? new Action<T>(ADSearchable.Current.Choose);
            minimumSize = new Vector2(160, 220);

            SetElements(elements, names, true);
            allElements = elementsForMenu;
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            base.ItemSelected(item);
            if (!(item is DropElement selected)) return;

            Selected = selected;
            onSelected(selected.toAdd);
        }

        public AdvancedDropdownItem FindParent(string name, List<AdvancedDropdownItem> categories)
        {
            for (int i = 0; i < categories.Count; i++)
            {
                if (categories[i].name == name) return categories[i];
            }

            return null;
        }

        #endregion

#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
        public class DropElement : AdvancedDropdownItem
        {
            public T toAdd;
            #region Implentations

            public AdvancedDropdownItem adItem;
            public DropElement parent;

            #endregion

            public DropElement(string name, T toAdd) : base(name)
            {
                this.name = name;
                this.toAdd = toAdd;
                #region Implentations
                adItem = new AdvancedDropdownItem(name);
                parent = null;
                #endregion
            }
        }


        public static List<DropElement> allElements = new List<DropElement>();

        public void SetElements(List<T> elements, List<string> names, bool overrideList = false)
        {
            if (elements.Count != names.Count)
            {
                UnityEngine.Debug.Log("[Searchable Dropdown] Wrong list counts!");
                return;
            }

            if (elementsForMenu.Count <= 1 || overrideList)
                for (int i = 0; i < elements.Count; i++)
                {
                    string name = names[i];
                    elementsForMenu.Add(new DropElement(name, elements[i]));
                }
        }


        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem(title);
            List<AdvancedDropdownItem> alreadyAddedParents = new List<AdvancedDropdownItem>();

            #region Managing parenting for elements

            for (int i = 0; i < elementsForMenu.Count; i++)
            {
                AdvancedDropdownItem parentDropItem = null;

                string[] parents = elementsForMenu[i].name.Split('/');

                for (int p = 0; p < parents.Length - 1; p++) // Checking if sections like "Transforming/Noise" are added
                { // -1 so we don't check for rule name as category
                    parentDropItem = FindParent(parents[p], alreadyAddedParents);

                    if (parentDropItem == null) // Parent category not added yet to the list
                    {
                        if (p == 0) // It's first depth parent name - so category in root
                        {
                            parentDropItem = new AdvancedDropdownItem(parents[p]);
                            root.AddChild(parentDropItem);
                            alreadyAddedParents.Add(parentDropItem);
                        }
                        else // It's another depth parent name - so child of other categories
                        {
                            var backParentItem = FindParent(parents[p - 1], alreadyAddedParents);

                            if (backParentItem != null)
                            {
                                parentDropItem = new AdvancedDropdownItem(parents[p]);
                                backParentItem.AddChild(parentDropItem);
                                alreadyAddedParents.Add(parentDropItem);
                            }
                        }
                    }
                }

                if (parents.Length > 1)
                    parentDropItem = FindParent(parents[parents.Length - 2], alreadyAddedParents);

                if (parentDropItem != null) // Found or new added
                {
                    int lastSlash = elementsForMenu[i].name.LastIndexOf('/');
                    if (lastSlash > 1 && lastSlash < elementsForMenu[i].name.Length - 1)
                    {
                        string nodeName = elementsForMenu[i].name.Substring(lastSlash + 1, elementsForMenu[i].name.Length - (lastSlash + 1));
                        var ruleItem = new DropElement(nodeName, elementsForMenu[i].toAdd);
                        parentDropItem.AddChild(ruleItem);
                    }
                }
                else
                {
                    if (parents.Length <= 1) // Elements without categories
                    {
                        var ruleItem = new DropElement(elementsForMenu[i].name, elementsForMenu[i].toAdd);
                        root.AddChild(ruleItem);
                    }
                }
            }

            #endregion

            return root;
        }
    }

}

#endif

namespace FimpossibleC.AnimationDesignerInternal
{
#if UNITY_6000_6_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class ADSearchable
    {

#if UNITY_2019_4_OR_NEWER
#else
        public static string ChoosingHelperID = "";
#endif

        public static bool CheckSubType = true;

        public sealed class SelectionResult
        {
            object choice;
            public bool IsSetted { get; private set; }

            public void Choose(object value)
            {
                choice = value;
                IsSetted = true;
            }

            public T Get<T>(bool extensiveTypeMatch = false) where T : UnityEngine.Object
            {
                if (choice != null)
                {
                    bool matches = extensiveTypeMatch && CheckSubType ? choice.GetType().IsSubclassOf(typeof(T)) : choice.GetType() == typeof(T);
                    if (!matches) return null;
                }

                return (T)Get();
            }

            public object Get()
            {
                object value = choice;
                choice = null;
                IsSetted = false;

                return value;
            }
        }

        public static SelectionResult Current { get; set; } = new SelectionResult();
        public static bool IsSetted => Current.IsSetted;
        public static void Choose(object value) => Current.Choose(value);
        public static T Get<T>(bool extensiveTypeMatch = false) where T : UnityEngine.Object => Current.Get<T>(extensiveTypeMatch);
        public static object Get() => Current.Get();
    }

}
