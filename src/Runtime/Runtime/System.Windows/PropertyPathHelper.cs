
/*===================================================================================
* 
*   Copyright (c) Userware/OpenSilver.net
*      
*   This file is part of the OpenSilver Runtime (https://opensilver.net), which is
*   licensed under the MIT license: https://opensource.org/licenses/MIT
*   
*   As stated in the MIT license, "the above copyright notice and this permission
*   notice shall be included in all copies or substantial portions of the Software."
*  
\*====================================================================================*/

using System.Reflection;

namespace System.Windows;

internal static class PropertyPathHelper
{
    public static object AccessValueByApplyingPropertyPathIfAny(object item, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return item;
        }

        object currentItem = item;

        // we need to get through the path and find the property that contains the value.
        foreach (Range range in path.AsSpan().Split('.'))
        {
            if (currentItem is null)
            {
                return DependencyProperty.UnsetValue;
            }

            Type type = currentItem.GetType();
            var memberArray = type.GetMember(path[range]);

            if (memberArray is null || memberArray.Length == 0)
            {
                return string.Empty; // the path cannot be followed until the end
            }

            switch (memberArray[0])
            {
                case FieldInfo field:
                    currentItem = field.GetValue(currentItem);
                    break;

                case PropertyInfo property:
                    currentItem = property.GetValue(currentItem);
                    break;

                default:
                    return string.Empty; // we are not supposed to go through another type of member
            }
        }

        return currentItem;
    }
}
