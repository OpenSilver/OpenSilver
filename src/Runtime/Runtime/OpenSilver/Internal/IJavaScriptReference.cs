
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

namespace OpenSilver.Internal;

/// <summary>
/// Marks an <see cref="IJavaScriptFormattable"/> that refers to an existing JavaScript object
/// (DOM element, callback, interop reference...). When passed as an interop argument, its
/// JavaScript expression is inserted into the generated code, so the script receives the
/// object itself rather than a string.
/// </summary>
internal interface IJavaScriptReference : IJavaScriptFormattable
{
}
