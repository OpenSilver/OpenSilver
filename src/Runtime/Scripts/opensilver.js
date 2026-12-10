

/*===================================================================================
*
*   Copyright (c) Userware (OpenSilver.net, CSHTML5.com)
*
*   This file is part of both the OpenSilver Runtime (https://opensilver.net), which
*   is licensed under the MIT license (https://opensource.org/licenses/MIT), and the
*   CSHTML5 Runtime (http://cshtml5.com), which is dual-licensed (MIT + commercial).
*
*   As stated in the MIT license, "the above copyright notice and this permission
*   notice shall be included in all copies or substantial portions of the Software."
*
\*====================================================================================*/

window.onCallBack = (function () {
    const opensilver = "OpenSilver";
    const opensilver_js_callback = "OnCallbackFromJavaScriptBrowser";
    const opensilver_js_error_callback = "OnCallbackFromJavaScriptError";

    function prepareCallbackArgs(args) {
        let callbackArgs;
        switch (typeof args) {
            case 'number':
            case 'string':
            case 'boolean':
                callbackArgs = args;
                break;
            case 'object':
                // if we deal with an array, we need to check
                // that all the items are primitive types.
                if (Array.isArray(args)) {
                    callbackArgs = [];
                    for (let i = 0; i < args.length; i++) {
                        let itemType = typeof args[i];
                        if ((args[i] === null || itemType === 'number' || itemType === 'string' || itemType === 'boolean' ||
                            // Check for TypedArray. This is used for reading binary data for FileReader for example
                            (ArrayBuffer.isView(args[i]) && !(args[i] instanceof DataView))
                        )) {
                            callbackArgs.push(args[i]);
                        } else {
                            callbackArgs.push(undefined);
                        }
                    }
                    break;
                }
            // if args === null, fall to next case.
            case 'undefined':
            default:
                callbackArgs = [];
                break;
        }

        return callbackArgs;
    }

    return {
        OnCallbackFromJavaScript: function (callbackId, idWhereCallbackArgsAreStored, callbackArgsObject, returnValue) {
            let formattedArgs = prepareCallbackArgs(callbackArgsObject);
            const res = DotNet.invokeMethod(opensilver, opensilver_js_callback, callbackId, idWhereCallbackArgsAreStored, formattedArgs, returnValue || false);
            if (returnValue) {
                return res;
            }
        },

        OnCallbackFromJavaScriptError: function (idWhereCallbackArgsAreStored) {
            DotNet.invokeMethod(opensilver, opensilver_js_error_callback, idWhereCallbackArgsAreStored);
        }
    };
})();

window._openSilverRuntime = (function () {
    const _textDecoder = new TextDecoder('utf-16le');
    const _init = (async function () {
        const dependencies = [];

        const styleheets = ['libs/cshtml5.css', 'libs/quill.core.css'];
        const scripts = ['libs/quill.min.js', 'libs/html-to-image.js', 'libs/filesaver.min.js'];
        const timestamp = new URL(document.currentScript.src).search;

        styleheets.forEach((name) => {
            dependencies.push(new Promise((resolve, reject) => {
                const url = name + timestamp;
                const stylesheet = document.createElement('link');
                stylesheet.setAttribute('rel', 'stylesheet');
                stylesheet.setAttribute('type', 'text/css');
                stylesheet.setAttribute('href', url);
                stylesheet.onload = () => { resolve(url); };
                stylesheet.onerror = () => { reject(url); };
                document.getElementsByTagName('head')[0].appendChild(stylesheet);
            }));
        });

        scripts.forEach((name) => {
            dependencies.push(new Promise((resolve, reject) => {
                const url = name + timestamp;
                const script = document.createElement('script');
                script.setAttribute('type', 'application/javascript');
                script.setAttribute('src', url);
                script.onload = () => { resolve(url); };
                script.onerror = () => { reject(url); };
                document.getElementsByTagName('head')[0].appendChild(script);
            }));
        });

        await Promise.all(dependencies);

        return new Promise((resolve, reject) => {
            const url = 'libs/cshtml5.js' + timestamp;
            const script = document.createElement('script');
            script.setAttribute('type', 'application/javascript');
            script.setAttribute('src', url);
            script.onload = () => { resolve(url); };
            script.onerror = () => { reject(url); };
            document.getElementsByTagName('head')[0].appendChild(script);
        });
    })();

    return {
        startAsync: async function () {
            try {
                await _init;
                return true;
            } catch (error) {
                console.error(error);
                return false;
            }
        },
        invokeJS: function (javaScriptToExecute, referenceId) {
            const result = eval(javaScriptToExecute);

            if (referenceId >= 0) {
                osjs.setRef(referenceId.toString(), result);
            }

            const resultType = typeof result;
            if (resultType == 'string' || resultType == 'number' || resultType == 'boolean') {
                return result;
            } else if (result == null) {
                return null;
            } else {
                return result + " [NOT USABLE DIRECTLY IN C#] (" + resultType + ")";
            }
        },
        invokeJSVoid: function (javaScriptToExecute) {
            eval(javaScriptToExecute);
        },
        invokePendingJS: function (span) {
            const view = span._unsafe_create_view();
            const javaScriptToExecute = _textDecoder.decode(view);
            eval(javaScriptToExecute);
        },
        createObjectURL: function (memoryView, mimeType) {
            const view = memoryView._unsafe_create_view();
            const blob = new Blob([view], { type: mimeType });
            return URL.createObjectURL(blob);
        },
        WBM: (function () {
            const _pixelBuffers = new Map();
            let _id = 0;

            function getImageData(img) {
                const canvas = document.createElement('canvas');
                canvas.height = img.height;
                canvas.width = img.width;
                const ctx = canvas.getContext('2d');
                ctx.imageSmoothingEnabled = true;
                ctx.webkitImageSmoothingEnabled = true;
                ctx.mozImageSmoothingEnabled = true;
                ctx.msImageSmoothingEnabled = true;
                ctx.drawImage(img, 0, 0);
                return ctx.getImageData(0, 0, ctx.canvas.width, ctx.canvas.height);
            }

            return {
                createFromBitmapSource: function (data, onSuccess, onError) {
                    const img = new Image();
                    img.src = data;
                    img.onload = function () {
                        try {
                            const imgData = getImageData(img);
                            const bufferId = _id++;
                            _pixelBuffers.set(bufferId, new Int32Array(imgData.data.buffer));
                            onSuccess(bufferId, imgData.width, imgData.height);
                        } catch (err) {
                            console.error(err);
                            onError(err.message);
                        }
                    };
                    img.onerror = function () {
                        onError('Failed to load image.')
                    };
                },
                renderUIElement: function (id, width, height, userTransform, onSuccess, onError) {
                    const element = document.getElementById(id);
                    const transform = new DOMMatrix([1 / window.devicePixelRatio, 0, 0, 1 / window.devicePixelRatio, 0, 0])
                        .multiplySelf(new DOMMatrix(userTransform));
                    const unfreeze = osjs.nativeScroll.freeze(element);
                    htmlToImage.toPixelData(element, {
                        width: width,
                        height: height,
                        pixelRatio: 1,
                        style: {
                            position: 'static',
                            transform: transform,
                            transformOrigin: '0% 0%',
                            backgroundColor: 'transparent',
                        },
                    }).then(
                        function (pixels) {
                            unfreeze();
                            const bufferId = _id++;
                            _pixelBuffers.set(bufferId, new Int32Array(pixels.buffer));
                            onSuccess(bufferId, width, height);
                        },
                        function (error) {
                            unfreeze();
                            onError(error.message);
                        },
                    );
                },
                fillInt32Buffer: function (buffer, id) {
                    const pixels = _pixelBuffers.get(id);
                    if (pixels) {
                        buffer.set(pixels, 0);
                    }
                },
            }
        })(),
        writeableImage: (function () {
            return {
                transferBytes: function (id, memoryView, width, height) {
                    const canvas = document.getElementById(id);
                    if (!canvas) return;
                    if (canvas.width !== width) canvas.width = width;
                    if (canvas.height !== height) canvas.height = height;
                    const renderData = canvas.renderData;
                    const imageData = renderData.getImageData(width, height);
                    if (imageData) {
                        memoryView.copyTo(new Uint8Array(imageData.data.buffer, imageData.data.byteOffset, imageData.data.byteLength));
                        renderData.context.putImageData(imageData, 0, 0);
                    }
                },
            };
        })(),
    }
})();
