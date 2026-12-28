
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

Object.defineProperty(window, 'osjs', {
    value: Object.freeze((function () {
        class CALLBACKS {
            constructor() {
                const NOOP = function () { };
                this.inputManagerEvent = NOOP;
                this.inputManagerPointerEvent = NOOP;
                this.textViewManagerInput = NOOP;
                this.textViewManagerScroll = NOOP;
                this.textViewManagerSelectionChange = NOOP;
                this.richTextViewManagerSelectionChange = NOOP;
                this.richTextViewManagerContentChange = NOOP;
                this.richTextViewManagerScroll = NOOP;
                this.imageLoad = NOOP;
                this.imageError = NOOP;
                this.resizeObserverSizeChange = NOOP;
                this.hyperlinkClick = NOOP;
                this.nativeScroll = NOOP;
            }
        }

        const CSS_CLASS = Object.freeze({
            ROOT: 'opensilver-root-element',
            UIELEMENT: 'opensilver-uielement',
            UIELEMENT_UNARRANGED: 'uielement-unarranged',
            UIELEMENT_COLLAPSED: 'uielement-collapsed',
            UIELEMENT_HIDDEN: 'uielement-hidden',
            TEXTBLOCK: 'opensilver-textblock',
            BORDER: 'opensilver-border',
            SHAPE: 'opensilver-shape',
            IMAGE: 'opensilver-image',
            WRITEABLEIMAGE: 'opensilver-writeableimage',
            TEXTBOXVIEW: 'opensilver-textboxview',
            PASSWORDBOXVIEW: 'opensilver-passwordboxview',
            INLINE: 'opensilver-inline',
            BLOCK: 'opensilver-block',
            LIST: 'opensilver-list',
            LISTITEM: 'opensilver-listitem',
            HYPERLINK: 'opensilver-hyperlink',
            POPUP: 'opensilver-popup',
            INKPRESENTER: 'opensilver-inkpresenter',
            POINTER_CAPTURED: 'opensilver-pointer-captured',
            NATIVE_SCROLLER: 'opensilver-native-scroller',
            NATIVE_SCROLLBARS: 'opensilver-native-scrollbars',
            SCROLL_CONTENT: 'opensilver-scroll-content',
        });

        // This enum must remain in sync with the enum in Key.cs
        const KEY = Object.freeze({
            Back: 8,
            Tab: 9,
            Return: 13,
            Shift: 16,
            Ctrl: 17,
            Alt: 18,
            Pause: 19,
            CapsLock: 20,
            Escape: 27,
            Space: 32,
            PageUp: 33,
            PageDown: 34,
            End: 35,
            Home: 36,
            Left: 37,
            Up: 38,
            Right: 39,
            Down: 40,
            Insert: 45,
            Delete: 46,
            D0: 48,
            D1: 49,
            D2: 50,
            D3: 51,
            D4: 52,
            D5: 53,
            D6: 54,
            D7: 55,
            D8: 56,
            D9: 57,
            LWin: 91,
            RWin: 92,
            NumPad0: 96,
            NumPad1: 97,
            NumPad2: 98,
            NumPad3: 99,
            NumPad4: 100,
            NumPad5: 101,
            NumPad6: 102,
            NumPad7: 103,
            NumPad8: 104,
            NumPad9: 105,
            Multiply: 106,
            Add: 107,
            Subtract: 109,
            Decimal: 110,
            Divide: 111,
            F1: 112,
            F2: 113,
            F3: 114,
            F4: 115,
            F5: 116,
            F6: 117,
            F7: 118,
            F8: 119,
            F9: 120,
            F10: 121,
            F11: 122,
            F12: 123,
            F13: 124,
            F14: 125,
            F15: 126,
            F16: 127,
            F17: 128,
            F18: 129,
            F19: 130,
            F20: 131,
            F21: 132,
            F22: 133,
            F23: 134,
            F24: 135,
            NumLock: 138,
            Scroll: 139,
            OemSemicolon: 140,
            OemPlus: 141,
            OemComma: 142,
            OemMinus: 143,
            OemPeriod: 144,
            OemQuestion: 145,
            OemTilde: 146,
            OemOpenBrackets: 149,
            OemPipe: 150,
            OemCloseBrackets: 151,
            OemQuotes: 152,
            OemBackslash: 154,
        });

        const _jsObjRef = new Map();
        const _callbacks = new CALLBACKS();
        const _performanceCounters = [];
        let _nextCallbackArgsId = 0;

        const _nativeScroll = Object.freeze((function () {
            const MODE = Object.freeze({
                NONE: 0,
                NATIVE: 1,
                MANAGED: 2,
            });

            // Unlike 'hidden', 'clip' does not make the element a scroll container (Safari 16+).
            const OVERFLOW_CLIP = CSS.supports('overflow-x', 'clip') ? 'clip' : 'hidden';

            function getState(element) {
                return element ? element._osScroll : undefined;
            }

            function isNativeScroller(element) {
                const state = getState(element);
                return state !== undefined && state.mode === MODE.NATIVE;
            }

            // Returns the native scroller if the element is the scroller itself or its content host
            // (in other words, the pointer is over an area of the scroller not covered by its content).
            function getScrollerFromHost(element) {
                if (!element) return null;
                if (isNativeScroller(element)) return getState(element).opaque ? null : element;
                const owner = element._osScrollOwner;
                if (owner && isNativeScroller(owner)) return getState(owner).opaque ? null : owner;
                return null;
            }

            function setPanAxis(scroller, property, value, enabled) {
                if (enabled) {
                    scroller.style.setProperty(property, value);
                } else {
                    scroller.style.removeProperty(property);
                }
            }

            function isInNativeScroller(element) {
                while (element) {
                    if (isNativeScroller(element)) return true;
                    element = element.parentElement;
                }
                return false;
            }

            // Overlay scrollbars take no space, so the browser cannot tell whether the pointer is over one:
            // they are at most this thick, including when they expand under the pointer.
            const SCROLLBAR_HIT_SIZE = 16;

            // The target is the scroller itself when the pointer is over its scrollbar or over an area not
            // covered by its content. The offsets are in the coordinates of the scroller (mirrored in RTL).
            function isOverScrollbar(target, e) {
                if (e.pointerType === 'touch' || !isNativeScroller(target) ||
                    !target.classList.contains(CSS_CLASS.NATIVE_SCROLLBARS)) {
                    return false;
                }
                const style = target.style;
                return (style.overflowY === 'scroll' && target.offsetWidth - e.offsetX <= SCROLLBAR_HIT_SIZE) ||
                    (style.overflowX === 'scroll' && target.offsetHeight - e.offsetY <= SCROLLBAR_HIT_SIZE);
            }

            function onScroll(e) {
                const scroller = e.currentTarget;
                const state = getState(scroller);
                if (!state || state.mode !== MODE.NATIVE || state.frozen) return;

                const x = scroller.scrollLeft;
                const y = scroller.scrollTop;
                if (x === state.lastX && y === state.lastY) return;

                state.lastX = x;
                state.lastY = y;
                _callbacks.nativeScroll(scroller.id, x, y);
            }

            function canScrollAxis(position, scrollSize, clientSize, delta) {
                if (delta > 0) return Math.ceil(position) < scrollSize - clientSize;
                if (delta < 0) return position > 0;
                return false;
            }

            function canScroll(scroller, dx, dy) {
                const style = scroller.style;
                return (style.overflowY === 'scroll' && canScrollAxis(scroller.scrollTop, scroller.scrollHeight, scroller.clientHeight, dy)) ||
                    (style.overflowX === 'scroll' && canScrollAxis(scroller.scrollLeft, scroller.scrollWidth, scroller.clientWidth, dx));
            }

            function getWheelDelta(scroller, e) {
                let dx = e.deltaX;
                let dy = e.deltaY;
                if (e.shiftKey && dx === 0) {
                    dx = dy;
                    dy = 0;
                }
                switch (e.deltaMode) {
                    case 1: // DOM_DELTA_LINE
                        dx *= 16;
                        dy *= 16;
                        break;
                    case 2: // DOM_DELTA_PAGE
                        dx *= scroller.clientWidth;
                        dy *= scroller.clientHeight;
                        break;
                }
                return [dx, dy];
            }

            return {
                getScrollerFromHost: getScrollerFromHost,
                isInNativeScroller: isInNativeScroller,
                isOverScrollbar: isOverScrollbar,
                api: Object.freeze({
                    // Snapshots (html-to-image) clone the DOM, which loses scroll positions. While a snapshot
                    // is taken, the scroll offsets are replaced by equivalent translations of the content.
                    // Returns the function that restores the scroll offsets.
                    freeze: function (element) {
                        const frozen = [];
                        if (element) {
                            const scrollers = Array.from(element.querySelectorAll('.' + CSS_CLASS.NATIVE_SCROLLER));
                            if (isNativeScroller(element)) scrollers.push(element);
                            for (const scroller of scrollers) {
                                const state = getState(scroller);
                                const x = scroller.scrollLeft;
                                const y = scroller.scrollTop;
                                if (state.frozen || (x === 0 && y === 0)) continue;
                                state.frozen = true;
                                state.content.style.transform = `translate(${-x}px,${-y}px)`;
                                scroller.scrollTo({ left: 0, top: 0, behavior: 'instant' });
                                frozen.push({ scroller: scroller, state: state, x: x, y: y });
                            }
                        }
                        return function () {
                            for (const f of frozen) {
                                f.state.content.style.transform = '';
                                f.scroller.scrollTo({ left: f.x, top: f.y, behavior: 'instant' });
                                f.state.frozen = false;
                            }
                        };
                    },
                    createHost: function (id, contentId) {
                        const scroller = document.getElementById(id);
                        if (!scroller || scroller._osScroll) return;

                        const content = document.createElement('div');
                        content.setAttribute('id', contentId);
                        content.classList.add(CSS_CLASS.SCROLL_CONTENT);
                        Object.defineProperty(content, '_osScrollOwner', { value: scroller });
                        scroller.appendChild(content);

                        Object.defineProperty(scroller, '_osScroll', {
                            value: { mode: MODE.NONE, opaque: false, content: content, lastX: 0, lastY: 0, listening: false },
                        });
                    },
                    // Overlay scrollbars (mobile devices, macOS, ...) take no space in the scroller.
                    hasOverlayScrollbars: function () {
                        const probe = document.createElement('div');
                        probe.style.cssText = 'position:absolute;visibility:hidden;width:100px;height:100px;border:0;overflow:scroll;';
                        document.body.appendChild(probe);
                        const isOverlay = probe.offsetWidth === probe.clientWidth && probe.offsetHeight === probe.clientHeight;
                        probe.remove();
                        return isOverlay;
                    },
                    // An opaque scroller is hit-testable by itself: the pointer is not routed to the elements
                    // underneath when it is over an area not covered by the content.
                    setMode: function (id, mode, canScrollX, canScrollY, opaque, scrollbars) {
                        const scroller = document.getElementById(id);
                        const state = getState(scroller);
                        if (!state) return;

                        state.mode = mode;
                        state.opaque = opaque;

                        if (mode === MODE.NATIVE) {
                            scroller.classList.add(CSS_CLASS.NATIVE_SCROLLER);
                            scroller.classList.toggle(CSS_CLASS.NATIVE_SCROLLBARS, scrollbars);
                            setPanAxis(scroller, '--os-pan-x', 'pan-x', canScrollX);
                            setPanAxis(scroller, '--os-pan-y', 'pan-y', canScrollY);
                            if (canScrollX || canScrollY) {
                                scroller.style.overflowX = canScrollX ? 'scroll' : 'hidden';
                                scroller.style.overflowY = canScrollY ? 'scroll' : 'hidden';
                                // Only the axes scrolled by this scroller or by an outer native scroller are panned
                                // by the browser (the custom properties are inherited), so that pans along other
                                // axes still reach the application, while pans can chain to outer scrollers.
                                scroller.style.touchAction = 'var(--os-pan-x,) var(--os-pan-y,)';
                            } else {
                                // There is nothing to scroll. Browsers restore the previous scroll position when the
                                // element becomes a scroll container again, so it is reset first.
                                scroller.scrollTo({ left: 0, top: 0, behavior: 'instant' });
                                scroller.style.overflowX = OVERFLOW_CLIP;
                                scroller.style.overflowY = OVERFLOW_CLIP;
                                scroller.style.touchAction = '';
                                state.lastX = 0;
                                state.lastY = 0;
                            }
                            if (!state.listening) {
                                scroller.addEventListener('scroll', onScroll, { passive: true });
                                state.listening = true;
                            }
                        } else {
                            scroller.classList.remove(CSS_CLASS.NATIVE_SCROLLER, CSS_CLASS.NATIVE_SCROLLBARS);
                            setPanAxis(scroller, '--os-pan-x', 'pan-x', false);
                            setPanAxis(scroller, '--os-pan-y', 'pan-y', false);
                            scroller.style.overflowX = '';
                            scroller.style.overflowY = '';
                            // A managed scroller pans in C# and needs to receive every pointer move.
                            scroller.style.touchAction = mode === MODE.MANAGED && (canScrollX || canScrollY) ? 'none' : '';
                            state.content.style.width = '';
                            state.content.style.height = '';
                            state.lastX = 0;
                            state.lastY = 0;
                        }
                    },
                    setExtent: function (id, width, height) {
                        const state = getState(document.getElementById(id));
                        if (!state) return;
                        state.content.style.width = width + 'px';
                        state.content.style.height = height + 'px';
                    },
                    scrollTo: function (id, x, y) {
                        const scroller = document.getElementById(id);
                        if (!isNativeScroller(scroller)) return;
                        scroller.scrollTo({ left: x, top: y, behavior: 'instant' });
                    },
                    scrollBy: function (id, dx, dy) {
                        const scroller = document.getElementById(id);
                        if (!isNativeScroller(scroller)) return;
                        scroller.scrollBy({ left: dx, top: dy, behavior: 'instant' });
                    },
                    // 0: the scroller cannot scroll in the wheel direction.
                    // 1: the browser will scroll the scroller natively (the target is inside it).
                    // 2: the target is outside the scroller (for instance on its scrollbars), so it was scrolled here.
                    onWheel: function (id, e) {
                        const scroller = document.getElementById(id);
                        if (!isNativeScroller(scroller) || !e) return 0;

                        const [dx, dy] = getWheelDelta(scroller, e);
                        if (!canScroll(scroller, dx, dy)) return 0;

                        if (scroller.contains(e.target)) return 1;

                        scroller.scrollBy({ left: dx, top: dy, behavior: 'smooth' });
                        return 2;
                    },
                }),
            };
        })());

        const _inputManager = Object.freeze((function () {
            // This must remain synchronized with the EVENTS enum defined in InputManager.cs.
            // Make sure to change both files if you update this!
            const EVENTS = {
                POINTER_MOVE: 0,
                POINTER_LEFT_DOWN: 1,
                POINTER_LEFT_UP: 2,
                POINTER_RIGHT_DOWN: 3,
                POINTER_RIGHT_UP: 4,
                POINTER_MIDDLE_DOWN: 5,
                POINTER_MIDDLE_UP: 6,
                POINTER_ENTER: 7,
                POINTER_LEAVE: 8,
                POINTER_OVER: 9,
                POINTER_CAPTURE_LOST: 10,
                WHEEL: 11,
                KEYDOWN: 12,
                KEYUP: 13,
                KEYPRESS: 14,
                FOCUS_IN: 15,
                FOCUS_OUT: 16,
                WINDOW_FOCUS: 17,
                WINDOW_BLUR: 18,
            };

            const MODIFIERKEYS = {
                NONE: 0,
                CONTROL: 1,
                ALT: 2,
                SHIFT: 4,
                WINDOWS: 8,
            };

            const POINTERBUTTONSTATE = {
                RELEASED: 0,
                PRESSED: 1,
            };

            const FocusManager = (function () {
                let _managedFocusUpdateCount = 0;

                return {
                    get isManagingFocus() {
                        return _managedFocusUpdateCount > 0;
                    },
                    focus: function (element, preventScroll = true) {
                        if (!element) return false;

                        element.setAttribute('tabindex', 0);

                        _managedFocusUpdateCount++;
                        try {
                            element.focus({ preventScroll: preventScroll });
                        } finally {
                            _managedFocusUpdateCount--;
                        }

                        return document.activeElement === element;
                    },
                    clearFocus: function () {
                        _managedFocusUpdateCount++;
                        try {
                            document.body.focus({ preventScroll: true });
                        } finally {
                            _managedFocusUpdateCount--;
                        }
                    },
                };
            })();

            let _root = null;
            let _modifiers = MODIFIERKEYS.NONE;
            let _pointerOver = null;
            let _pointerCapture = null;
            let _activePointerId = null;
            let _activePointerType = null;
            let _pressedButtons = 0;
            let _suppressContextMenu = false;
            let _scrollbarPointerId = null;

            function setModifiers(e) {
                _modifiers = MODIFIERKEYS.NONE;
                if (e.ctrlKey)
                    _modifiers |= MODIFIERKEYS.CONTROL;
                if (e.altKey)
                    _modifiers |= MODIFIERKEYS.ALT;
                if (e.shiftKey)
                    _modifiers |= MODIFIERKEYS.SHIFT;
                if (e.metaKey)
                    _modifiers |= MODIFIERKEYS.WINDOWS;
            }

            function setMouseButtons(e) {
                _pressedButtons = e.buttons;
            }

            function setActivePointer(e) {
                setMouseButtons(e);
                _activePointerId = isPointerDown() ? e.pointerId : null;
                _activePointerType = isPointerDown() ? e.pointerType : null;
            }

            function getClosestElement(element) {
                while (element) {
                    if (element.xamlid) {
                        return element;
                    }

                    element = element.parentElement;
                }

                return null;
            }

            function getClosestElementId(element) {
                const e = getClosestElement(element);
                if (e) {
                    return e.xamlid;
                }
                return '';
            }

            // A native scroller must be hit-testable for the browser to scroll it from areas not covered by its
            // content. Those areas are transparent in XAML, so the pointer is routed to the element underneath.
            function getHitTarget(target, e) {
                if (_pointerCapture !== null) return target;

                const scroller = _nativeScroll.getScrollerFromHost(target);
                if (scroller === null) return target;

                const elements = document.elementsFromPoint(e.clientX, e.clientY);
                for (let i = elements.indexOf(target) + 1; i < elements.length; i++) {
                    const element = elements[i];
                    if (element !== scroller && !scroller.contains(element)) {
                        return element;
                    }
                }

                return null;
            }

            function isScrollKey(e) {
                switch (e.key) {
                    case 'ArrowUp':
                    case 'ArrowDown':
                    case 'ArrowLeft':
                    case 'ArrowRight':
                    case 'PageUp':
                    case 'PageDown':
                    case 'Home':
                    case 'End':
                    case ' ':
                        return true;
                }
                return false;
            }

            function isEditable(element) {
                if (!element) return false;
                if (element.isContentEditable) return true;
                switch (element.tagName) {
                    case 'INPUT':
                    case 'TEXTAREA':
                    case 'SELECT':
                        return true;
                }
                return false;
            }

            function isPointerDown() {
                const mask = 7; // (left: 1) | (right: 2) | (middle: 4)
                return (_pressedButtons & mask) !== 0;
            }

            function isButtonPressed(button) {
                return (_pressedButtons & button) == button;
            }

            function updatePointerOver(pointerOver, e) {
                if (_pointerOver !== pointerOver) {
                    _pointerOver = pointerOver;
                    invokePointerCallback(_pointerOver, EVENTS.POINTER_OVER, e);
                }
            }

            function getPointerPosition(x, y, relativeTo) {
                if (relativeTo) {
                    const relativeToBounds = relativeTo.getBoundingClientRect();
                    const bodyBounds = document.body.getBoundingClientRect();
                    x -= (relativeToBounds.left - bodyBounds.left);
                    y -= (relativeToBounds.top - bodyBounds.top);
                }

                return [x, y];
            }

            function invokePointerCallback(element, type, e) {
                const relativeTo = element ? document.getElementById(element.windowid) : _root;
                const [pageX, pageY] = getPointerPosition(e.pageX, e.pageY, relativeTo);
                _callbacks.inputManagerPointerEvent(getClosestElementId(element), type, e, e.pointerType === 'touch', pageX, pageY, _modifiers);
            }

            function initDom() {
                document.addEventListener('pointerdown', function (e) {
                    if (!e.isHandled) {
                        setActivePointer(e);
                        switch (e.button) {
                            case 0:
                                _callbacks.inputManagerPointerEvent('', EVENTS.POINTER_LEFT_DOWN, e, e.pointerType === 'touch', 0, 0, _modifiers);
                                break;
                            case 1:
                                _callbacks.inputManagerPointerEvent('', EVENTS.POINTER_MIDDLE_DOWN, e, e.pointerType === 'touch', 0, 0, _modifiers);
                                break;
                            case 2:
                                _callbacks.inputManagerPointerEvent('', EVENTS.POINTER_RIGHT_DOWN, e, e.pointerType === 'touch', 0, 0, _modifiers);
                                break;
                        }
                    }
                });

                document.addEventListener('pointerup', function (e) {
                    if (!e.isHandled) {
                        setActivePointer(e);
                    }
                });

                document.addEventListener('mousedown', function (e) {
                    if (!e.isHandled) {
                        setMouseButtons(e);
                    }
                });

                document.addEventListener('mouseup', function (e) {
                    if (!e.isHandled) {
                        setMouseButtons(e);
                    }
                });

                document.addEventListener('pointermove', function (e) {
                    if (!e.isHandled) {
                        setModifiers(e);
                    }
                });

                document.addEventListener('contextmenu', function (e) {
                    if (_suppressContextMenu ||
                        (_pointerCapture !== null && this !== _pointerCapture.element)) {
                        _suppressContextMenu = false;
                        e.preventDefault();
                    }
                });

                document.addEventListener('keydown', function (e) { setModifiers(e); });

                document.addEventListener('keyup', function (e) { setModifiers(e); });

                window.addEventListener('focus', function (e) { _callbacks.inputManagerEvent('', EVENTS.WINDOW_FOCUS, e); });

                window.addEventListener('blur', function (e) {
                    _callbacks.inputManagerEvent('', EVENTS.WINDOW_BLUR, e);
                    _modifiers = MODIFIERKEYS.NONE;
                });
            };

            initDom();

            return {
                registerRoot: function (rootId) {
                    if (_root !== null) return;

                    const root = document.getElementById(rootId);
                    if (!root) return;

                    _root = root;

                    // Set windowid on the root element for coordinate translation.
                    Object.defineProperty(root, 'windowid', {
                        value: rootId,
                        writable: false,
                        configurable: true,
                    });

                    // Make sure the root div is keyboard focusable, so that we can tab into the app.
                    root.tabIndex = Math.max(root.tabIndex, 0);

                    root.classList.add(CSS_CLASS.ROOT);

                    root.addEventListener('focusin', function (e) {
                        if (FocusManager.isManagingFocus) return;

                        // Try to reconnect the focused element to a known OpenSilver element.
                        const xamlid = getClosestElementId(e.target);
                        if (xamlid) {
                            _callbacks.inputManagerEvent(xamlid, EVENTS.FOCUS_IN, e);
                        } else {
                            // Root element received focus. Check if previous focused element belongs to
                            // the app. If yes, then move focus here again silently.
                            if (e.currentTarget === e.target) {
                                if (getClosestElementId(e.relatedTarget)) {
                                    if (FocusManager.focus(e.relatedTarget)) {
                                        return;
                                    }
                                }
                            }

                            _callbacks.inputManagerEvent('', EVENTS.FOCUS_OUT, e);
                        }
                    });

                    root.addEventListener('focusout', function (e) {
                        if (FocusManager.isManagingFocus) return;

                        if (e.relatedTarget && !e.currentTarget.contains(e.relatedTarget)) {
                            _callbacks.inputManagerEvent('', EVENTS.FOCUS_OUT, e);
                        }
                    });

                    root.addEventListener('pointermove', function (e) {
                        e.isHandled = true;
                        setModifiers(e);
                        const target = getHitTarget(e.target, e);
                        if (target !== e.target) {
                            updatePointerOver(getClosestElement(target), e);
                        }
                        invokePointerCallback(getClosestElement(target), EVENTS.POINTER_MOVE, e);
                    });

                    root.addEventListener('wheel', function (e) {
                        // Zoom in/out request, takes priority over OpenSilver
                        if (e.ctrlKey) return;
                        // Only support vertical scroll
                        if (e.deltaY === 0) return;
                        e.isHandled = true;
                        setModifiers(e);
                        invokePointerCallback(
                            getClosestElement((_pointerCapture !== null ? _pointerCapture.element : null) || getHitTarget(e.target, e)),
                            EVENTS.WHEEL,
                            e);
                    });

                    root.addEventListener('pointerdown', function (e) {
                        e.isHandled = true;
                        setModifiers(e);
                        setActivePointer(e);
                        // As with the ScrollBars of a template, pressing a platform scrollbar neither reaches the
                        // elements underneath nor moves the focus. The browser handles it.
                        if (_pointerCapture === null && _nativeScroll.isOverScrollbar(e.target, e)) {
                            _scrollbarPointerId = e.pointerId;
                            return;
                        }
                        _scrollbarPointerId = null;
                        const target = getClosestElement(getHitTarget(e.target, e));
                        switch (e.button) {
                            case 0:
                                invokePointerCallback(target, EVENTS.POINTER_LEFT_DOWN, e);
                                break;
                            case 1:
                                invokePointerCallback(target, EVENTS.POINTER_MIDDLE_DOWN, e);
                                break;
                            case 2:
                                invokePointerCallback(target, EVENTS.POINTER_RIGHT_DOWN, e);
                                break;
                        }
                    });

                    root.addEventListener('pointerup', function (e) {
                        e.isHandled = true;
                        setModifiers(e);
                        setActivePointer(e);
                        if (_scrollbarPointerId === e.pointerId) {
                            _scrollbarPointerId = null;
                            return;
                        }
                        const target = getClosestElement(getHitTarget(e.target, e));
                        switch (e.button) {
                            case 0:
                                invokePointerCallback(target, EVENTS.POINTER_LEFT_UP, e);
                                break;
                            case 1:
                                invokePointerCallback(target, EVENTS.POINTER_MIDDLE_UP, e);
                                break;
                            case 2:
                                invokePointerCallback(target, EVENTS.POINTER_RIGHT_UP, e);
                                break;
                        }
                    });

                    // Fired when the browser takes over a touch to pan a native scroller: no pointerup follows.
                    root.addEventListener('pointercancel', function (e) {
                        setActivePointer(e);
                    });

                    root.addEventListener('mousedown', function (e) {
                        e.isHandled = true;
                        setMouseButtons(e);
                    });

                    root.addEventListener('mouseup', function (e) {
                        e.isHandled = true;
                        setMouseButtons(e);
                    });

                    root.addEventListener('lostpointercapture', function (e) {
                        if (_pointerCapture !== null && _pointerCapture.element === e.target) {
                            _pointerCapture = null;
                            // The capture can be lost without being released, e.g. when the browser starts panning.
                            document.body.classList.remove(CSS_CLASS.POINTER_CAPTURED);
                            invokePointerCallback(getClosestElement(e.target), EVENTS.POINTER_CAPTURE_LOST, e);
                        }
                    });

                    root.addEventListener('pointerout', function (e) {
                        const target = e.relatedTarget !== null && e.currentTarget.contains(e.relatedTarget) ?
                            getClosestElement(e.relatedTarget) :
                            null;
                        updatePointerOver(target, e);
                    });

                    root.addEventListener('pointerover', function (e) {
                        const target = getClosestElement(getHitTarget(e.target, e));
                        updatePointerOver(target, e);
                    });

                    root.addEventListener('keypress', function (e) {
                        _callbacks.inputManagerEvent('', EVENTS.KEYPRESS, e);
                    });

                    root.addEventListener('keydown', function (e) {
                        setModifiers(e);
                        _callbacks.inputManagerEvent('', EVENTS.KEYDOWN, e);
                        // Keyboard scrolling is done by ScrollViewer in C#. Keys left unhandled must not
                        // scroll native scrollers, as nothing scrolls in that case in Silverlight. Native HTML
                        // content (e.g. HtmlPresenter, video controls) keeps its default key behavior.
                        if (!e.defaultPrevented && isScrollKey(e) && e.target.xamlid && !isEditable(e.target) &&
                            _nativeScroll.isInNativeScroller(e.target)) {
                            e.preventDefault();
                        }
                    });

                    root.addEventListener('keyup', function (e) {
                        setModifiers(e);
                        _callbacks.inputManagerEvent('', EVENTS.KEYUP, e);
                    });
                },
                addListeners: function (view) {
                    if (!view) return;

                    view.addEventListener('pointerenter', function (e) {
                        setModifiers(e);
                        invokePointerCallback(getClosestElement(e.currentTarget), EVENTS.POINTER_ENTER, e);
                    });

                    view.addEventListener('pointerleave', function (e) {
                        setModifiers(e);
                        invokePointerCallback(getClosestElement(e.currentTarget), EVENTS.POINTER_LEAVE, e);
                    });
                },
                getModifiers: function () {
                    return _modifiers;
                },
                capturePointer: function (id) {
                    const element = document.getElementById(id);
                    const pointerId = _activePointerId;
                    if (element && pointerId !== null && isPointerDown()) {
                        try {
                            element.setPointerCapture(pointerId);
                        } catch (error) {
                            return false;
                        }

                        if (!element.hasPointerCapture(pointerId)) {
                            return false;
                        }

                        document.body.classList.add(CSS_CLASS.POINTER_CAPTURED);

                        _pointerCapture = {
                            element: element,
                            pointerId: pointerId,
                        };

                        return true;
                    }
                    return false;
                },
                releasePointerCapture: function () {
                    const capture = _pointerCapture;
                    _pointerCapture = null;
                    if (capture !== null && capture.element.hasPointerCapture(capture.pointerId)) {
                        document.body.classList.remove(CSS_CLASS.POINTER_CAPTURED);
                        try {
                            capture.element.releasePointerCapture(capture.pointerId);
                        } catch (error) { }
                    }
                },
                getPointerButtonState: function (button) {
                    return isButtonPressed(button) ? POINTERBUTTONSTATE.PRESSED : POINTERBUTTONSTATE.RELEASED;
                },
                suppressContextMenu: function (value) {
                    _suppressContextMenu = value;
                },
                setCursor: function (cursor, forceCursor) {
                    if (_root === null) return false;

                    _root.style.cursor = cursor;
                    _root.style.setProperty('--cursor-override', forceCursor ? cursor : '');

                    return true;
                },
                focus: function (id) {
                    const element = document.getElementById(id);
                    // On a tap the on-screen keyboard opens for this focus; preventScroll would leave it covering the input.
                    const isTapOnTextInput = _activePointerType === 'touch' && element !== null &&
                        (element.tagName === 'TEXTAREA' || element.tagName === 'INPUT');
                    return FocusManager.focus(element, !isTapOnTextInput);
                },
                clearFocus: function () {
                    FocusManager.clearFocus();
                },
            };
        })());

        function eventCallback(callbackId, args, sync) {
            const argsArray = args;
            const argsId = 'callback_args_' + _nextCallbackArgsId++;
            _jsObjRef.set(argsId, argsArray);
            if (sync) {
                const v = window.onCallBack.OnCallbackFromJavaScript(callbackId, argsId, argsArray, true);
                _jsObjRef.delete(argsId);
                return v;
            } else {
                setTimeout(
                    function () {
                        window.onCallBack.OnCallbackFromJavaScript(callbackId, argsId, argsArray, false);
                    }, 1);
            }
        }

        function errorCallback(error, index) {
            const argsId = 'callback_args_' + _nextCallbackArgsId++;
            const argsArr = [];
            argsArr[0] = error.message;
            argsArr[1] = index;
            _jsObjRef.set(argsId, argsArr);
            window.onCallBack.OnCallbackFromJavaScriptError(argsId);
        }

        function dumpProperties(id, ...names) {
            if (DotNet && DotNet.invokeMethod) {
                return DotNet.invokeMethod('OpenSilver', 'DumpProperties', id, names);
            }
            return null;
        }

        function setXamlId(element, id) {
            Object.defineProperty(element, 'xamlid', {
                value: id,
                writable: false,
            });
        }

        function setWindowId(element, id) {
            Object.defineProperty(element, 'windowid', {
                value: id,
                writable: false,
            });
        }

        function createVisualElement(tagName, id, windowid) {
            const element = document.createElement(tagName);
            element.setAttribute('id', id);
            setXamlId(element, id);
            setWindowId(element, windowid);
            Object.defineProperty(element, 'dump', {
                get() { return dumpProperties(id); }
            });
            return element;
        }

        function createLayoutElement(tagName, id, windowid) {
            const element = createVisualElement(tagName, id, windowid);
            element.classList.add(CSS_CLASS.UIELEMENT, CSS_CLASS.UIELEMENT_UNARRANGED);
            _inputManager.addListeners(element);
            return element;
        }

        // Elements marked with 'data-os-foreign' are added by libraries (for example animation
        // ghosts and overlays) and are not counted as children of the visual tree.
        function getChildAtVisualIndex(parent, index) {
            const children = parent.children;
            if (index < 0 || index >= children.length) return null;

            let i = 0;
            for (const child of children) {
                if (child.hasAttribute('data-os-foreign')) continue;
                if (i++ === index) return child;
            }

            return null;
        }

        return {
            initialize: function (
                inputManagerCallback,
                inputManagerPointerCallback,
                textViewManagerInputCallback,
                textViewManagerScrollCallback,
                textViewManagerSelectionChangeCallback,
                richTextViewManagerSelectionChangeCallback,
                richTextViewManagerContentChangeCallback,
                richTextViewManagerScrollCallback,
                imageLoadCallback,
                imageErrorCallback,
                resizeObserverSizeChangeCallback,
                hyperlinkClickCallback,
                nativeScrollCallback) {
                _callbacks.inputManagerEvent = inputManagerCallback;
                _callbacks.inputManagerPointerEvent = inputManagerPointerCallback;
                _callbacks.textViewManagerInput = textViewManagerInputCallback;
                _callbacks.textViewManagerScroll = textViewManagerScrollCallback;
                _callbacks.textViewManagerSelectionChange = textViewManagerSelectionChangeCallback;
                _callbacks.richTextViewManagerSelectionChange = richTextViewManagerSelectionChangeCallback;
                _callbacks.richTextViewManagerContentChange = richTextViewManagerContentChangeCallback;
                _callbacks.richTextViewManagerScroll = richTextViewManagerScrollCallback;
                _callbacks.imageLoad = imageLoadCallback;
                _callbacks.imageError = imageErrorCallback;
                _callbacks.resizeObserverSizeChange = resizeObserverSizeChangeCallback;
                _callbacks.hyperlinkClick = hyperlinkClickCallback;
                _callbacks.nativeScroll = nativeScrollCallback;
            },
            getRef: function (id) {
                return _jsObjRef.get(id);
            },
            setRef: function (id, reference) {
                return _jsObjRef.set(id, reference);
            },
            deleteRef: function (id) {
                _jsObjRef.delete(id);
            },
            getRefCount: function () {
                return _jsObjRef.size;
            },
            createObjectURL: function (base64, mimeType) {
                const binary = atob(base64);
                const length = binary.length;
                const bytes = new Uint8Array(length);

                for (let i = 0; i < length; i++) {
                    bytes[i] = binary.charCodeAt(i);
                }

                const blob = new Blob([bytes], { type: mimeType });
                return URL.createObjectURL(blob);
            },
            revokeURL: function (url) {
                URL.revokeObjectURL(url);
            },
            addToPerformanceCounters: function (name, initialTime) {
                const elapsedTime = performance.now() - initialTime;
                let counter = _performanceCounters[name];
                if (counter === undefined) {
                    counter = {
                        time: 0,
                        count: 0,
                    };
                    _performanceCounters[name] = counter;
                }
                counter.time += elapsedTime;
                counter.count += 1;
            },
            viewProfilerResults: function () {
                if (Object.keys(_performanceCounters).length > 0) {
                    const sortedPerformanceCountersNames = [];
                    for (const name in _performanceCounters) {
                        sortedPerformanceCountersNames[sortedPerformanceCountersNames.length] = name;
                    }
                    sortedPerformanceCountersNames.sort();
                    for (let i = 0; i < sortedPerformanceCountersNames.length; i++) {
                        const name = sortedPerformanceCountersNames[i];
                        const counter = _performanceCounters[name];
                        console.log('=== ' + name + ' ===');
                        console.log('Total time: ' + counter.time + 'ms');
                        console.log('Number of calls: ' + counter.count);
                        if (counter.count > 0)
                            console.log('Average time per call: ' + (counter.time / counter.count) + 'ms');
                        console.log('');
                    }
                    console.log('### RESULTS IN CSV FORMAT: ###');
                    let s = 'Description,Total time in ms, Number of calls' + '\n';
                    for (let i = 0; i < sortedPerformanceCountersNames.length; i++) {
                        const name = sortedPerformanceCountersNames[i];
                        const counter = _performanceCounters[name];
                        s += name + ',' + counter.time + ',' + counter.count + '\n';
                    }
                    console.log(s);
                }
            },
            getCallbackFunc: function (callbackId, sync) {
                return function () {
                    return eventCallback(callbackId,
                        Array.prototype.slice.call(arguments),
                        sync);
                };
            },
            callScriptSafe: function (referenceId, javaScriptToExecute, errorCallBackId) {
                try {
                    const result = eval(javaScriptToExecute);
                    _jsObjRef.set(referenceId, result);
                    return result;
                } catch (error) {
                    errorCallback(error, errorCallBackId);
                }
            },
            getAppParams: function (id) {
                const element = document.getElementById(id);
                if (element) {
                    return JSON.stringify(
                        Array.from(
                            element.getElementsByTagName("param"),
                            (p) => { return { Name: p.name, Value: p.value }; }));
                }
                return JSON.stringify([]);
            },
            createVisual: function (tagName, id, parent, index) {
                if (typeof parent === 'string') parent = document.getElementById(parent);
                if (parent == null) return null;

                const element = createVisualElement(tagName, id, parent.windowid);

                const next = getChildAtVisualIndex(parent, index);
                if (next === null) {
                    parent.appendChild(element);
                } else {
                    parent.insertBefore(element, next);
                }

                return element;
            },
            createLayout: function (tagName, id, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const element = createLayoutElement(tagName, id, parent.windowid);
                parent.appendChild(element);
            },
            createTextBlock: function (id, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const element = createLayoutElement('div', id, parent.windowid);
                element.classList.add(CSS_CLASS.TEXTBLOCK);

                parent.appendChild(element);
            },
            createBorder: function (id, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const element = createLayoutElement('div', id, parent.windowid);
                element.classList.add(CSS_CLASS.BORDER);

                parent.appendChild(element);
            },
            createInkPresenter: function (id, canvasId, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const element = createLayoutElement('div', id, parent.windowid);
                const canvas = createVisualElement('canvas', canvasId, parent.windowid);
                canvas.classList.add(CSS_CLASS.INKPRESENTER);

                element.appendChild(canvas);
                parent.appendChild(element);
            },
            createPopupRoot: function (id, rootElementId, pointerEvents) {
                const rootElement = document.getElementById(rootElementId);
                if (!rootElement) return;

                const popupRoot = createVisualElement('div', id, rootElement.windowid);
                popupRoot.classList.add(CSS_CLASS.POPUP);
                popupRoot.style.pointerEvents = pointerEvents;

                rootElement.appendChild(popupRoot);
            },
            createWindowHostRoot: function (id, rootElementId) {
                const rootElement = document.getElementById(rootElementId);
                if (!rootElement) return;

                const element = createVisualElement('div', id, rootElement.windowid);
                element.classList.add('opensilver-window-host-root');
                element.style.pointerEvents = 'none';
                element.addEventListener('dragstart', function (e) { e.preventDefault(); });

                rootElement.appendChild(element);
            },
            createTaskbarItemRoot: function (id, rootElementId) {
                const rootElement = document.getElementById(rootElementId);
                if (!rootElement) return;

                const element = createVisualElement('div', id, rootElement.windowid);
                element.classList.add('opensilver-taskbar-item-root');

                rootElement.appendChild(element);
            },
            createWindowOverlay: function (id, rootElementId, pointerEvents) {
                const rootElement = document.getElementById(rootElementId);
                if (!rootElement) return;

                const overlay = document.createElement('div');
                overlay.setAttribute('id', id);
                overlay.classList.add('opensilver-window-overlay');
                overlay.style.pointerEvents = pointerEvents;
                setWindowId(overlay, rootElement.windowid);

                rootElement.appendChild(overlay);
            },
            createInline: function (tagName, id, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const inline = document.createElement(tagName);
                inline.setAttribute('id', id);
                inline.classList.add(CSS_CLASS.INLINE);

                parent.appendChild(inline);
            },
            createBlock: function (tagName, id, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const block = document.createElement(tagName);
                block.setAttribute('id', id);
                block.classList.add(CSS_CLASS.BLOCK);

                parent.appendChild(block);
            },
            createList: function (tagName, id, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const list = document.createElement(tagName);
                list.setAttribute('id', id);
                list.classList.add(CSS_CLASS.BLOCK, CSS_CLASS.LIST);

                parent.appendChild(list);
            },
            createListItem: function (tagName, id, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const listItem = document.createElement(tagName);
                listItem.setAttribute('id', id);
                listItem.classList.add(CSS_CLASS.LISTITEM);

                parent.appendChild(listItem);
            },
            createHyperlink: function (tagName, id, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const hyperlink = document.createElement(tagName);
                hyperlink.setAttribute('id', id);
                hyperlink.classList.add(CSS_CLASS.HYPERLINK);
                hyperlink.addEventListener('click', function (e) {
                    _callbacks.hyperlinkClick(id);
                });

                parent.appendChild(hyperlink);
            },
            createShape: function (svgTagName, svgId, shapeId, defsId, parentId) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
                svg.classList.add(CSS_CLASS.UIELEMENT, CSS_CLASS.SHAPE, CSS_CLASS.UIELEMENT_UNARRANGED);
                _inputManager.addListeners(svg, false);
                svg.setAttribute('id', svgId);
                setXamlId(svg, svgId);
                setWindowId(svg, parent.windowid);
                Object.defineProperty(svg, 'dump', {
                    get() { return dumpProperties(svgId); }
                });
                const shape = document.createElementNS('http://www.w3.org/2000/svg', svgTagName);
                shape.setAttribute('id', shapeId);
                shape.setAttribute('vector-effect', 'non-scaling-stroke');
                setXamlId(shape, shapeId);
                setWindowId(shape, parent.windowid);
                svg.appendChild(shape);
                const defs = document.createElementNS('http://www.w3.org/2000/svg', 'defs');
                defs.setAttribute('id', defsId);
                svg.appendChild(defs);
                parent.appendChild(svg);
            },
            createSvg: function (id, parentId, tagName) {
                const parent = document.getElementById(parentId);
                if (!parent) return;

                const svg = document.createElementNS('http://www.w3.org/2000/svg', tagName);
                svg.setAttribute('id', id);
                parent.appendChild(svg);
            },
            drawSvgLinearGradient: function (id, x1, y1, x2, y2, units, spreadMethod, transform, opacity, ...stops) {
                const linearGradient = document.getElementById(id);
                if (linearGradient) {
                    linearGradient.setAttribute('x1', x1);
                    linearGradient.setAttribute('y1', y1);
                    linearGradient.setAttribute('x2', x2);
                    linearGradient.setAttribute('y2', y2);
                    linearGradient.setAttribute('gradientUnits', units);
                    linearGradient.setAttribute('spreadMethod', spreadMethod);
                    linearGradient.setAttribute('gradientTransform', transform);

                    linearGradient.innerHTML = '';
                    for (let i = 0; i < stops.length; i += 2) {
                        const stop = document.createElementNS('http://www.w3.org/2000/svg', 'stop');
                        stop.setAttribute('offset', stops[i]);
                        stop.style.stopColor = stops[i + 1];
                        stop.style.stopOpacity = opacity;
                        linearGradient.appendChild(stop);
                    }
                }
            },
            drawSvgRadialGradient: function (id, cx, cy, r, units, spreadMethod, transform, opacity, ...stops) {
                const radialGradient = document.getElementById(id);
                if (radialGradient) {
                    radialGradient.setAttribute('cx', cx);
                    radialGradient.setAttribute('cy', cy);
                    radialGradient.setAttribute('r', r);
                    radialGradient.setAttribute('gradientUnits', units);
                    radialGradient.setAttribute('spreadMethod', spreadMethod);
                    radialGradient.setAttribute('gradientTransform', transform);

                    radialGradient.innerHTML = '';
                    for (let i = 0; i < stops.length; i += 2) {
                        const stop = document.createElementNS('http://www.w3.org/2000/svg', 'stop');
                        stop.setAttribute('offset', stops[i]);
                        stop.style.stopColor = stops[i + 1];
                        stop.style.stopOpacity = opacity;
                        radialGradient.appendChild(stop);
                    }
                }
            },
            drawSvgPattern: (function () {
                const TileMode = {
                    None: 0,
                    FlipX: 1,
                    FlipY: 2,
                    FlipXY: 3,
                    Tile: 4,
                };

                const AlignmentX = {
                    Left: 0,
                    Center: 1,
                    Right: 2,
                };

                const AlignmentY = {
                    Top: 0,
                    Center: 1,
                    Bottom: 2,
                };

                const BrushMappingMode = {
                    Absolute: 0,
                    RelativeToBoundingBox: 1,
                };

                const Stretch = {
                    None: 0,
                    Fill: 1,
                    Uniform: 2,
                    UniformToFill: 3,
                };

                function clear(element) {
                    element.setAttribute('width', 0);
                    element.setAttribute('height', 0);
                }

                return function (patternId, cropId, imageId, shapeId, tileMode, vpUnits, vpXr, vpYr, vpWr, vpHr, vbUnits, vbXr, vbYr, vbWr, vbHr, stretch, alignX, alignY) {
                    // ImageBrush.SvgPattern DOM layout:
                    //   <pattern>        tile placement + tiling rule (TileMode + Viewport*Units)
                    //     <svg id=crop>  Viewport bounds + Viewbox->Viewport mapping (Stretch + Alignment).
                    //                    Its overflow="hidden" (default) clips the source content to the
                    //                    Viewport edges.
                    //       <image>      natural-size source bitmap (preserveAspectRatio="none", set in C#)
                    //
                    // Per WPF semantics (TileBrush docs):
                    //   "TileBrush contents are never clipped to the Viewbox. However, TileBrush
                    //    contents are clipped to the edges of the Viewport, which sets the values for
                    //    the base tile."
                    // So the Viewbox only defines the *source rectangle that maps to the Viewport*;
                    // image content outside the Viewbox region still appears (as long as it falls
                    // inside the Viewport after the Stretch/Alignment-driven mapping). The only
                    // clipping that happens is at the Viewport edges, which is exactly what the
                    // crop <svg>'s default overflow="hidden" provides.
                    //
                    // Coordinate systems:
                    //   - user space:    the shape's parent <svg> user space (DIPs).
                    //   - content space: the pattern's content coordinate system. With
                    //                    patternContentUnits="userSpaceOnUse", per the SVG spec the
                    //                    content origin is *translated to the top-left corner of each
                    //                    tile*. So content (0, 0) sits at user-space (pattern.x,
                    //                    pattern.y) for every tile, NOT at the SVG origin.
                    //   - image-pixel space: set up by crop's viewBox, scaled by crop's
                    //                    preserveAspectRatio rule onto the crop bounds.
                    //
                    // We always use patternUnits=patternContentUnits="userSpaceOnUse" and pre-compute
                    // every coordinate in DIPs from the shape's getBBox(); a nested <svg> inside a
                    // pattern with objectBoundingBox content units is not reliable across browsers.
                    //
                    // Property enum values (must match the C# enums):
                    //   TileMode:        0=None, 4=Tile  (FlipX/FlipY/FlipXY not implemented)
                    //   BrushMappingMode (viewportUnits/viewboxUnits): 0=Absolute, 1=RelativeToBoundingBox
                    //   Stretch:         0=None, 1=Fill, 2=Uniform, 3=UniformToFill
                    //   AlignmentX:      0=Left, 1=Center, 2=Right
                    //   AlignmentY:      0=Top,  1=Center, 2=Bottom

                    const pattern = document.getElementById(patternId);
                    const crop = document.getElementById(cropId);
                    const image = document.getElementById(imageId);
                    const shape = document.getElementById(shapeId);

                    if (!pattern || !crop || !image || !shape) return;

                    // Tag this invocation with a monotonically increasing token stored on the
                    // <pattern> node. A late onload from an earlier call would otherwise be
                    // able to overwrite the attributes written by a later call (the order in
                    // which load events on different <img> instances fire is not guaranteed
                    // by the HTML spec, especially for the same URL hitting the memory cache),
                    // so any apply() whose token no longer matches the latest one is dropped.
                    const token = (pattern._drawToken | 0) + 1;
                    pattern._drawToken = token;

                    const src = image.getAttribute('href');
                    if (!src) {
                        clear(crop);
                        return;
                    }

                    const img = new Image();
                    img.src = src;

                    const apply = function () {
                        if (pattern._drawToken !== token) return; // superseded by a newer call

                        const natW = img.naturalWidth;
                        const natH = img.naturalHeight;
                        if (natW <= 0 || natH <= 0) {
                            clear(crop);
                            return;
                        }

                        // 1. Resolve Viewbox to absolute image-pixel coordinates.
                        let vbX, vbY, vbW, vbH;
                        if (vbUnits === BrushMappingMode.RelativeToBoundingBox) {
                            vbX = vbXr * natW;
                            vbY = vbYr * natH;
                            vbW = vbWr * natW;
                            vbH = vbHr * natH;
                        } else {
                            vbX = vbXr;
                            vbY = vbYr;
                            vbW = vbWr;
                            vbH = vbHr;
                        }

                        if (vbW <= 0 || vbH <= 0) {
                            clear(crop);
                            return;
                        }

                        // 2. Shape bounding box (in the shape's parent <svg> user space, in DIPs).
                        let bboxX = 0, bboxY = 0, bboxW = 0, bboxH = 0;
                        try {
                            const b = shape.getBBox();
                            bboxX = b.x;
                            bboxY = b.y;
                            bboxW = b.width;
                            bboxH = b.height;
                        } catch (e) {
                            // getBBox may throw before the element is laid out; treat as empty.
                        }

                        // 3. Resolve Viewport to DIPs relative to the shape bbox's top-left.
                        let vpX, vpY, vpW, vpH;
                        if (vpUnits === BrushMappingMode.RelativeToBoundingBox) {
                            vpX = vpXr * bboxW;
                            vpY = vpYr * bboxH;
                            vpW = vpWr * bboxW;
                            vpH = vpHr * bboxH;
                        } else {
                            vpX = vpXr;
                            vpY = vpYr;
                            vpW = vpWr;
                            vpH = vpHr;
                        }

                        if (vpW <= 0 || vpH <= 0) {
                            clear(crop);
                            return;
                        }

                        // 4. <pattern> bounds in user space, and crop <svg> origin in pattern content
                        //    space (which has its origin at the tile's top-left in user space).
                        //
                        //    TileMode.Tile -> tile = Viewport (so it repeats across the shape).
                        //                     Tile origin in user space = (bboxX+vpX, bboxY+vpY), so
                        //                     the crop <svg> sits at content (0, 0) to fill the tile.
                        //    TileMode.None -> tile = full shape bbox (so it never repeats; the base
                        //                     tile is placed inside it by the crop <svg>).
                        //                     Tile origin = shape bbox top-left, so the crop <svg>
                        //                     sits at content (vpX, vpY) inside the shape.
                        pattern.setAttribute('patternUnits', 'userSpaceOnUse');
                        pattern.setAttribute('patternContentUnits', 'userSpaceOnUse');

                        let cropOriginX, cropOriginY;
                        if (tileMode === TileMode.None) {
                            pattern.setAttribute('x', bboxX);
                            pattern.setAttribute('y', bboxY);
                            pattern.setAttribute('width', bboxW);
                            pattern.setAttribute('height', bboxH);
                            cropOriginX = vpX;
                            cropOriginY = vpY;
                        } else {
                            // Tile (any not-yet-supported flip mode falls back to Tile)
                            pattern.setAttribute('x', bboxX + vpX);
                            pattern.setAttribute('y', bboxY + vpY);
                            pattern.setAttribute('width', vpW);
                            pattern.setAttribute('height', vpH);
                            cropOriginX = 0;
                            cropOriginY = 0;
                        }

                        // 5. Crop <svg> bounds are always exactly the Viewport (so overflow="hidden"
                        //    clips at the Viewport edges, matching WPF). The viewBox defines the
                        //    image-pixel rectangle that maps to those bounds.
                        //
                        //    - Stretch != None: viewBox = the Viewbox. preserveAspectRatio implements
                        //      Fill ("none"), Uniform ("<align> meet"), UniformToFill ("<align> slice").
                        //      Image content outside the Viewbox is *not* clipped at the Viewbox -- it
                        //      simply maps to crop-output coordinates outside the [0..vpW, 0..vpH]
                        //      window and is then trimmed by overflow="hidden".
                        //
                        //    - Stretch = None: viewBox spans the Viewport in image-pixel units, shifted
                        //      so that the Viewbox's top-left lands at (alignDipX, alignDipY) inside
                        //      the Viewport. preserveAspectRatio="none" plus matching viewBox/output
                        //      sizes gives a 1:1 DIP-to-pixel mapping (the brush's "natural size"
                        //      behavior). Image content outside the Viewbox naturally appears wherever
                        //      it lands inside the Viewport.
                        let cropVbX, cropVbY, cropVbW, cropVbH, preserveAR;

                        if (stretch === Stretch.None) {
                            let alignDipX, alignDipY;

                            if (alignX === AlignmentX.Left) {
                                alignDipX = 0;
                            } else if (alignX === AlignmentX.Right) {
                                alignDipX = vpW - vbW;
                            } else {
                                alignDipX = (vpW - vbW) / 2;
                            }

                            if (alignY === AlignmentY.Top) {
                                alignDipY = 0;
                            } else if (alignY === AlignmentY.Bottom) {
                                alignDipY = vpH - vbH;
                            } else {
                                alignDipY = (vpH - vbH) / 2;
                            }

                            cropVbX = vbX - alignDipX;
                            cropVbY = vbY - alignDipY;
                            cropVbW = vpW;
                            cropVbH = vpH;
                            preserveAR = 'none';
                        } else {
                            cropVbX = vbX;
                            cropVbY = vbY;
                            cropVbW = vbW;
                            cropVbH = vbH;

                            const xa = alignX === AlignmentX.Left ? 'xMin' : (alignX === AlignmentX.Right ? 'xMax' : 'xMid');
                            const ya = alignY === AlignmentY.Top ? 'YMin' : (alignY === AlignmentY.Bottom ? 'YMax' : 'YMid');

                            if (stretch === Stretch.Fill) {
                                preserveAR = 'none';
                            } else if (stretch === Stretch.Uniform) {
                                preserveAR = `${xa}${ya} meet`;
                            } else if (stretch === Stretch.UniformToFill) {
                                preserveAR = `${xa}${ya} slice`;
                            } else {
                                preserveAR = 'none';
                            }
                        }

                        crop.setAttribute('x', cropOriginX);
                        crop.setAttribute('y', cropOriginY);
                        crop.setAttribute('width', vpW);
                        crop.setAttribute('height', vpH);
                        crop.setAttribute('viewBox', `${cropVbX} ${cropVbY} ${cropVbW} ${cropVbH}`);
                        crop.setAttribute('preserveAspectRatio', preserveAR);

                        // 6. Image always at natural size at the origin of the image-pixel coord system.
                        image.setAttribute('x', 0);
                        image.setAttribute('y', 0);
                        image.setAttribute('width', natW);
                        image.setAttribute('height', natH);
                    };

                    img.decode().then(apply, apply);
                };
            })(),
            arrangeRectangle: function (id, x, y, width, height) {
                const rect = document.getElementById(id);
                if (rect) {
                    rect.setAttribute('x', x);
                    rect.setAttribute('y', y);
                    rect.setAttribute('width', width);
                    rect.setAttribute('height', height);
                }
            },
            arrangeEllipse: function (id, rx, ry, penThickness) {
                const ellipse = document.getElementById(id);
                if (ellipse) {
                    ellipse.setAttribute('rx', rx);
                    ellipse.setAttribute('ry', ry);
                    ellipse.setAttribute('cx', rx + penThickness / 2.0);
                    ellipse.setAttribute('cy', ry + penThickness / 2.0);
                }
            },
            getBBox: function (id) {
                const svgElement = document.getElementById(id);
                if (svgElement && svgElement instanceof SVGElement) {
                    const bbox = svgElement.getBBox();
                    return `${bbox.x} ${bbox.y} ${bbox.width} ${bbox.height}`;
                }
                return '0 0 0 0';
            },
            setCSS: function (id, propertyName, value, priority) {
                const element = document.getElementById(id);
                if (element) {
                    element.style.setProperty(propertyName, value, priority);
                }
            },
            setAttr: function (id, attributeName, value) {
                const element = document.getElementById(id);
                if (element) {
                    element.setAttribute(attributeName, value);
                }
            },
            unsetAttr: function (id, attributeName) {
                const element = document.getElementById(id);
                if (element) {
                    element.removeAttribute(attributeName);
                }
            },
            setProp: function (id, propertyName, value) {
                const element = document.getElementById(id);
                if (element) {
                    element[propertyName] = value;
                }
            },
            getProp: function (id, propertyName) {
                const element = document.getElementById(id);
                if (element) {
                    return element[propertyName];
                }
                return undefined;
            },
            addClass: function (id, className) {
                const element = document.getElementById(id);
                if (element) {
                    element.classList.add(className);
                }
            },
            removeClass: function (id, className) {
                const element = document.getElementById(id);
                if (element) {
                    element.classList.remove(className);
                }
            },
            addListener: function (id, eventName, handler) {
                const element = document.getElementById(id);
                if (element) {
                    element.addEventListener(eventName, handler);
                }
            },
            transformToVisual: function (id, relativeToId) {
                const element = document.getElementById(id);
                const relativeTo = document.getElementById(relativeToId);
                if (element && relativeTo) {
                    const elementBounds = element.getBoundingClientRect();
                    const relativeToBounds = relativeTo.getBoundingClientRect();
                    const x = elementBounds.left - relativeToBounds.left;
                    const y = elementBounds.top - relativeToBounds.top;
                    return `${x},${y}`;
                }
                return '0,0';
            },
            scrollToVisual: function (id) {
                const element = document.getElementById(id);
                if (element) {
                    element.scrollIntoView({ block: 'nearest' });
                }
            },
            detachView: function (id) {
                const element = document.getElementById(id);
                if (element) {
                    element.remove();
                }
            },
            setFocus: function (element) {
                if (!element) return;

                setTimeout(function () {
                    element.setAttribute('tabindex', 0);
                    element.focus({ preventScroll: true });
                });
            },
            setVisible: function (id) {
                const element = document.getElementById(id);
                if (element) {
                    element.classList.remove(CSS_CLASS.UIELEMENT_COLLAPSED, CSS_CLASS.UIELEMENT_HIDDEN);
                }
            },
            setCollapsed: function (id) {
                const element = document.getElementById(id);
                if (element) {
                    element.classList.remove(CSS_CLASS.UIELEMENT_HIDDEN);
                    element.classList.add(CSS_CLASS.UIELEMENT_COLLAPSED);
                }
            },
            setHidden: function (id) {
                const element = document.getElementById(id);
                if (element) {
                    element.classList.remove(CSS_CLASS.UIELEMENT_COLLAPSED);
                    element.classList.add(CSS_CLASS.UIELEMENT_HIDDEN);
                }
            },
            arrange: function (id, left, top, width, height) {
                const element = document.getElementById(id);
                if (element) {
                    element.style.left = left + 'px';
                    element.style.top = top + 'px';
                    element.style.width = width + 'px';
                    element.style.height = height + 'px';
                    element.classList.remove(CSS_CLASS.UIELEMENT_UNARRANGED);
                }
            },
            attachMeasurementService: function (ownerId) {
                const owner = document.getElementById(ownerId);
                if (!owner || owner._measurementService) return;

                const htmlMeasurer = document.createElement('div');
                htmlMeasurer.style.position = 'absolute';
                htmlMeasurer.style.visibility = 'hidden';
                htmlMeasurer.style.height = '';
                htmlMeasurer.style.width = '';
                htmlMeasurer.style.boxSizing = 'border-box';
                htmlMeasurer.style.whiteSpace = 'pre';
                htmlMeasurer.style.left = '-100000px';
                htmlMeasurer.style.top = '-100000px';
                htmlMeasurer.style.textAlign = 'left';
                owner.appendChild(htmlMeasurer);

                Object.defineProperty(owner, '_measurementService', {
                    value: Object.freeze((function () {
                        const canvasMeasurer = document.createElement('canvas').getContext('2d');
                        return {
                            measureTextView: function (element, whiteSpace, overflowWrap, maxWidth, emptyVal) {
                                if (element instanceof HTMLTextAreaElement) {
                                    let text = element.value.length === 0 ? emptyVal : element.value;
                                    // if the text ends with a new line, we need to add one more or it will not be measured
                                    if (text.endsWith('\n')) text += '\n';
                                    htmlMeasurer.textContent = text;
                                } else {
                                    htmlMeasurer.innerHTML = element.innerHTML.length === 0 ? emptyVal : element.innerHTML;
                                }

                                htmlMeasurer.style.fontSize = element.style.fontSize;
                                htmlMeasurer.style.fontWeight = element.style.fontWeight;
                                htmlMeasurer.style.fontFamily = element.style.fontFamily;
                                htmlMeasurer.style.fontStyle = element.style.fontStyle;
                                htmlMeasurer.style.letterSpacing = element.style.letterSpacing;
                                htmlMeasurer.style.lineHeight = element.style.lineHeight;
                                htmlMeasurer.style.setProperty('--line-stacking-strategy', element.style.getPropertyValue('--line-stacking-strategy'));

                                htmlMeasurer.style.whiteSpace = whiteSpace;
                                htmlMeasurer.style.overflowWrap = overflowWrap;
                                htmlMeasurer.style.maxWidth = maxWidth;

                                const rect = htmlMeasurer.getBoundingClientRect();
                                const size = Math.ceil(rect.width) + '|' + Math.ceil(rect.height);

                                htmlMeasurer.innerHTML = '';

                                return size;
                            },
                            measureTextBlock: function (innerHTML, whiteSpace, overflowWrap, lineHeight, lineStackingStrategy, maxWidth) {
                                htmlMeasurer.innerHTML = innerHTML;
                                htmlMeasurer.style.fontSize = '';
                                htmlMeasurer.style.fontWeight = '';
                                htmlMeasurer.style.fontFamily = '';
                                htmlMeasurer.style.fontStyle = '';
                                htmlMeasurer.style.lineHeight = lineHeight;
                                htmlMeasurer.style.setProperty('--line-stacking-strategy', lineStackingStrategy);
                                htmlMeasurer.style.letterSpacing = '';
                                htmlMeasurer.style.whiteSpace = whiteSpace;
                                htmlMeasurer.style.overflowWrap = overflowWrap;
                                htmlMeasurer.style.maxWidth = maxWidth;

                                const rect = htmlMeasurer.getBoundingClientRect();
                                const size = rect.width + '|' + rect.height;

                                htmlMeasurer.innerHTML = '';

                                return size;
                            },
                            measureBaseline: function (fonts) {
                                let baselineOffset = 0.0;
                                for (const font of fonts) {
                                    canvasMeasurer.font = font;
                                    baselineOffset = Math.max(baselineOffset, canvasMeasurer.measureText('').fontBoundingBoxAscent);
                                }
                                return baselineOffset;
                            },
                        };
                    })()),
                    writable: false,
                    configurable: false,
                });
            },
            measureTextBlock: function (measurerId, innerHTML, whiteSpace, overflowWrap, lineHeight, lineStackingStrategy, maxWidth) {
                const owner = document.getElementById(measurerId);
                if (owner && owner._measurementService) {
                    return owner._measurementService.measureTextBlock(innerHTML, whiteSpace, overflowWrap, lineHeight, lineStackingStrategy, maxWidth);
                }
                return '0|0';
            },
            measureTextView: function (measurerId, id, whiteSpace, overflowWrap, maxWidth, emptyVal) {
                const owner = document.getElementById(measurerId);
                if (owner && owner._measurementService) {
                    const element = document.getElementById(id);
                    if (element) {
                        return owner._measurementService.measureTextView(element, whiteSpace, overflowWrap, maxWidth, emptyVal);
                    }
                }
                return '0|0';
            },
            measureBaseline: function (measurerId, ...fonts) {
                const owner = document.getElementById(measurerId);
                if (owner && owner._measurementService) {
                    return owner._measurementService.measureBaseline(fonts);
                }
                return 0.0;
            },
            elementsFromPoint: function (x, y) {
                const ids = [];
                const hitTestResults = document.elementsFromPoint(x, y);
                for (const el of hitTestResults) {
                    const xamlid = el.xamlid;
                    // Native scrollers are hit-testable for the browser only (see getHitTarget).
                    if (xamlid && _nativeScroll.getScrollerFromHost(el) === null) {
                        ids.push(xamlid);
                    }
                }
                return JSON.stringify(ids);
            },
            loadFont: async function (family, source, loadedCallback) {
                try {
                    const font = new FontFace(family, source);
                    await font.load();
                    document.fonts.add(font);
                    loadedCallback(true);
                } catch (error) {
                    loadedCallback(false);
                }
            },
            getSystemColor: function (color) {
                if (CSS.supports('color', color)) {
                    const div = document.createElement('div');
                    div.style.color = color;
                    div.style.display = 'none';
                    document.body.appendChild(div);
                    const computedColor = window.getComputedStyle(div).color;
                    document.body.removeChild(div);
                    return computedColor;
                }
                return '';
            },
            keyFromKeyboardEvent: function (event) {
                // 1 - Try to use the physical key location when it is safe (i.e. layout independent)
                // 2 - Attempt to map from the produced key
                // 3 - Return keyCode

                switch (event.code) {
                    case 'Digit0': return KEY.D0;
                    case 'Digit1': return KEY.D1;
                    case 'Digit2': return KEY.D2;
                    case 'Digit3': return KEY.D3;
                    case 'Digit4': return KEY.D4;
                    case 'Digit5': return KEY.D5;
                    case 'Digit6': return KEY.D6;
                    case 'Digit7': return KEY.D7;
                    case 'Digit8': return KEY.D8;
                    case 'Digit9': return KEY.D9;
                    case 'Numpad0': return KEY.NumPad0;
                    case 'Numpad1': return KEY.NumPad1;
                    case 'Numpad2': return KEY.NumPad2;
                    case 'Numpad3': return KEY.NumPad3;
                    case 'Numpad4': return KEY.NumPad4;
                    case 'Numpad5': return KEY.NumPad5;
                    case 'Numpad6': return KEY.NumPad6;
                    case 'Numpad7': return KEY.NumPad7;
                    case 'Numpad8': return KEY.NumPad8;
                    case 'Numpad9': return KEY.NumPad9;
                    case 'NumpadEnter': return KEY.Return;
                    case 'NumpadDecimal': return KEY.Decimal;
                    case 'NumpadMultiply': return KEY.Multiply;
                    case 'NumpadAdd': return KEY.Add;
                    case 'NumpadSubtract': return KEY.Subtract;
                    case 'NumpadDivide': return KEY.Divide;
                    case 'NumLock': return KEY.NumLock;
                    case 'F1': return KEY.F1;
                    case 'F2': return KEY.F2;
                    case 'F3': return KEY.F3;
                    case 'F4': return KEY.F4;
                    case 'F5': return KEY.F5;
                    case 'F6': return KEY.F6;
                    case 'F7': return KEY.F7;
                    case 'F8': return KEY.F8;
                    case 'F9': return KEY.F9;
                    case 'F10': return KEY.F10;
                    case 'F11': return KEY.F11;
                    case 'F12': return KEY.F12;
                    case 'F13': return KEY.F13;
                    case 'F14': return KEY.F14;
                    case 'F15': return KEY.F15;
                    case 'F16': return KEY.F16;
                    case 'F17': return KEY.F17;
                    case 'F18': return KEY.F18;
                    case 'F19': return KEY.F19;
                    case 'F20': return KEY.F20;
                    case 'F21': return KEY.F21;
                    case 'F22': return KEY.F22;
                    case 'F23': return KEY.F23;
                    case 'F24': return KEY.F24;
                }

                if (event.key.length === 1) {
                    if (event.key >= 'A' && event.key <= 'Z') {
                        return event.key.charCodeAt(0);
                    }

                    if (event.key >= 'a' && event.key <= 'z') {
                        return event.key.charCodeAt(0) - 32;
                    }
                }

                switch (event.key) {
                    case 'Backspace': return KEY.Back;
                    case 'Tab': return KEY.Tab;
                    case 'Enter': return KEY.Return;
                    case 'Shift': return KEY.Shift;
                    case 'Control': return KEY.Ctrl;
                    case 'Alt': return KEY.Alt;
                    case 'AltGraph': return KEY.Alt;
                    case 'Pause': return KEY.Pause;
                    case 'CapsLock': return KEY.CapsLock;
                    case 'Escape': return KEY.Escape;
                    case ' ': return KEY.Space;
                    case 'PageUp': return KEY.PageUp;
                    case 'PageDown': return KEY.PageDown;
                    case 'End': return KEY.End;
                    case 'Home': return KEY.Home;
                    case 'ArrowLeft': return KEY.Left;
                    case 'ArrowUp': return KEY.Up;
                    case 'ArrowRight': return KEY.Right;
                    case 'ArrowDown': return KEY.Down;
                    case 'Insert': return KEY.Insert;
                    case 'Delete': return KEY.Delete;
                    case 'Meta': return event.location === KeyboardEvent.DOM_KEY_LOCATION_RIGHT ? KEY.RWin : KEY.LWin;
                    case 'ScrollLock': return KEY.Scroll;
                    case ';': return KEY.OemSemicolon;
                    case '+': return KEY.OemPlus;
                    case ',': return KEY.OemComma;
                    case '-': return KEY.OemMinus;
                    case '.': return KEY.OemPeriod;
                    case '?': return KEY.OemQuestion;
                    case '~': return KEY.OemTilde;
                    case '[': return KEY.OemOpenBrackets;
                    case '{': return KEY.OemOpenBrackets;
                    case '|': return KEY.OemPipe;
                    case ']': return KEY.OemCloseBrackets;
                    case '}': return KEY.OemCloseBrackets;
                    case '\'': return KEY.OemQuotes;
                    case '\\': return KEY.OemBackslash;
                }

                return event.keyCode;
            },
            nativeScroll: _nativeScroll.api,
            htmlPresenter: Object.freeze({
                createView: function (id, contentId, parentId, useShadowDom) {
                    const parent = document.getElementById(parentId);
                    if (!parent) return;

                    const view = createLayoutElement('div', id, parent.windowid);
                    const content = document.createElement('div');
                    content.setAttribute('id', contentId);
                    if (useShadowDom) {
                        content.attachShadow({ mode: 'open' });
                    }

                    view.appendChild(content);
                    parent.appendChild(view);
                },
                setHtml: function (id, html) {
                    const view = document.getElementById(id);
                    if (view) {
                        if (view.shadowRoot) {
                            view.shadowRoot.innerHTML = html;
                        } else {
                            view.innerHTML = html;
                        }
                    }
                },
                getDomElement: function (id) {
                    const view = document.getElementById(id);
                    if (view) {
                        if (view.shadowRoot) {
                            if (view.shadowRoot.hasChildNodes()) {
                                return view.shadowRoot.firstChild;
                            }
                        } else {
                            if (view.hasChildNodes()) {
                                return view.firstChild;
                            }
                        }
                    }
                    return undefined;
                },
                onKeyDownNative: function (id, e) {
                    const view = document.getElementById(id);
                    if (!view || !e) return false;

                    switch (e.key) {
                        case 'ArrowLeft':
                            return view.scrollLeft > 0;
                        case 'ArrowRight':
                            return view.scrollLeft < (view.scrollWidth - view.clientWidth);
                        case 'ArrowUp':
                        case 'PageUp':
                        case 'Home':
                            return view.scrollTop > 0;
                        case 'ArrowDown':
                        case 'PageDown':
                        case 'End':
                            return view.scrollTop < (view.scrollHeight - view.clientHeight);
                    }

                    return false;
                },
                onWheelNative: function (id, e) {
                    const view = document.getElementById(id);
                    if (!view || !e || e.deltaY === 0) return false;

                    if (e.deltaY > 0) {
                        if (e.shiftKey) {
                            return view.scrollLeft < (view.scrollWidth - view.clientWidth);
                        } else {
                            return view.scrollTop < (view.scrollHeight - view.clientHeight);
                        }
                    } else {
                        if (e.shiftKey) {
                            return view.scrollLeft > 0;
                        } else {
                            return view.scrollTop > 0;
                        }
                    }
                },
                measureNative: function (id) {
                    const view = document.getElementById(id);
                    if (view) {
                        // The bounds include the transforms of the element and its ancestors (e.g. an animation in
                        // progress), which must not affect the layout. The computed size does not, but it is not
                        // always the size of the box ('offsetWidth/Height' tell when it is), and it is less precise:
                        // it is snapped to 1/64 px, the precision of the layout in browsers, or text could wrap.
                        const getLayoutLength = function (boundsLength, computedLength, offsetLength) {
                            const length = Math.round(parseFloat(computedLength) * 64) / 64;
                            const isTransformed = Math.abs(length - offsetLength) < 1 && Math.abs(length - boundsLength) > 0.1;
                            return Math.round((isTransformed ? length : boundsLength) * 1000) / 1000;
                        };

                        const bounds = view.getBoundingClientRect();
                        const style = window.getComputedStyle(view);
                        const width = getLayoutLength(bounds.width, style.width, view.offsetWidth);
                        const height = getLayoutLength(bounds.height, style.height, view.offsetHeight);
                        return `${width},${height}`;
                    }
                    return '0,0';
                }
            }),
            mediaElement: Object.freeze({
                play: function (id) {
                    const media = document.getElementById(id);
                    if (media) {
                        media.play();
                    }
                },
                pause: function (id) {
                    const media = document.getElementById(id);
                    if (media) {
                        media.pause();
                    }
                },
                stop: function (id) {
                    const media = document.getElementById(id);
                    if (media) {
                        media.pause();
                        media.currentTime = 0;
                    }
                },
                canPlayType: function (id, type) {
                    const media = document.getElementById(id);
                    if (media) {
                        return media.canPlayType(type);
                    }
                    return '';
                },
                resetSource: function (id) {
                    const media = document.getElementById(id);
                    if (media) {
                        media.removeAttribute('src');
                        media.load();
                    }
                }
            }),
            openFileDialog: Object.freeze((function () {
                const _dialogs = new Map();
                return {
                    createDialog: function (id, changeCallback, changeCompleteCallback, cancelCallback) {
                        if (_dialogs.has(id)) {
                            throw new Error(`A dialog with id '${id}' has already been registered.`)
                        }

                        const dialog = document.createElement('input');
                        dialog.type = 'file';

                        dialog.addEventListener('change', function () {
                            if (dialog.files.length === 0) {
                                changeCompleteCallback();
                                return;
                            }

                            const reader = new FileReader();

                            // Reading each file sequentially, some results were null when running concurrently
                            function readNext(i) {
                                const file = dialog.files[i];

                                reader.onload = function () {
                                    changeCallback(file.name, reader.result.substr(reader.result.indexOf(',') + 1));

                                    if (dialog.files.length > i + 1) {
                                        readNext(i + 1);
                                    } else {
                                        // Triggers finished callback
                                        changeCompleteCallback();
                                    }
                                };

                                // For performance improvements, readAsArrayBuffer could be used and Uint8Array sent to C#,
                                // this has been optimized in .NET 6. However, this would require changes to the C# callback method,
                                // the array cannot be received as object (must be byte[]).
                                reader.readAsDataURL(file);
                            }

                            readNext(0);
                        });

                        dialog.addEventListener('cancel', function () {
                            cancelCallback();
                        });

                        _dialogs.set(id, dialog);
                    },
                    deleteDialog: function (id) {
                        _dialogs.delete(id);
                    },
                    showDialog: function (id) {
                        const dialog = _dialogs.get(id);
                        if (!dialog) {
                            throw new Error(`Cannot find a dialog associated with id '${id}'.`);
                        }

                        try {
                            dialog.showPicker();
                            return '';
                        } catch (error) {
                            return error.message;
                        }
                    },
                    setMultiple: function (id, value) {
                        const dialog = _dialogs.get(id);
                        if (!dialog) {
                            throw new Error(`Cannot find a dialog associated with id '${id}'.`);
                        }

                        if (value) {
                            dialog.setAttribute('multiple', 'multiple');
                        } else {
                            dialog.removeAttribute('multiple');
                        }
                    },
                    setAccept: function (id, value) {
                        const dialog = _dialogs.get(id);
                        if (!dialog) {
                            throw new Error(`Cannot find a dialog associated with id '${id}'.`);
                        }

                        if (value) {
                            dialog.setAttribute('accept', value);
                        } else {
                            dialog.removeAttribute('accept');
                        }
                    },
                };
            })()),
            browserService: Object.freeze((function () {
                const JSTYPE = {
                    ERROR: -1,
                    VOID: 0,
                    STRING: 1,
                    INTEGER: 2,
                    DOUBLE: 3,
                    BOOLEAN: 4,
                    OBJECT: 5,
                    HTMLELEMENT: 6,
                    HTMLCOLLECTION: 7,
                    HTMLDOCUMENT: 8,
                    HTMLWINDOW: 9,
                };

                const INTEROP_RESULT = {
                    ERROR: 0,
                    VOID: 1,
                    OBJECT: 2,
                    MEMBER: 3,
                };

                let _id = 0;
                const _idToObj = new Map();
                const _objToId = new Map();

                let _isInitialized = false;
                let _getMemberCallback = null;
                let _setPropertyCallback = null;
                let _invokeMethodCallback = null;
                let _addEventListenerCallback = null;

                function checkInitialized() {
                    if (!_isInitialized) {
                        throw new Error('browserService has not been initialized yet.');
                    }
                };

                function createManagedObject(id, isDelegate) {
                    const o = isDelegate ? function () { } : {};
                    o.id = id;
                    Object.defineProperty(o, 'id', { writable: false });

                    const handler = {
                        get: function (target, prop, receiver) {
                            switch (prop) {
                                case 'addEventListener':
                                    return function (event, handler) {
                                        const r = addDotNetEventListener(target, event, JSON.stringify(conv(handler)));
                                        switch (r.type) {
                                            case INTEROP_RESULT.ERROR:
                                                throw new Error(r.value);
                                        }
                                    };
                                case 'removeEventListener':
                                    return function (event, handler) {
                                        const r = removeDotNetEventListener(target, event, JSON.stringify(conv(handler)));
                                        switch (r.type) {
                                            case INTEROP_RESULT.ERROR:
                                                throw new Error(r.value);
                                        }
                                    };
                                default:
                                    const r = getDotNetMember(target, prop);
                                    switch (r.type) {
                                        case INTEROP_RESULT.ERROR:
                                            throw new Error(r.value);
                                        case INTEROP_RESULT.OBJECT:
                                            return r.value;
                                        case INTEROP_RESULT.MEMBER:
                                            return function (...args) {
                                                const r = invokeDotNetMethod(target, prop, JSON.stringify(args.map(function (x) { return conv(x); })));
                                                switch (r.type) {
                                                    case INTEROP_RESULT.ERROR:
                                                        throw new Error(r.value);
                                                    case INTEROP_RESULT.OBJECT:
                                                        return r.value;
                                                }
                                            };
                                    }
                            }
                        },
                        set: function (target, prop, value, receiver) {
                            const r = setDotNetProperty(target, prop, JSON.stringify(conv(value)));
                            switch (r.type) {
                                case INTEROP_RESULT.ERROR:
                                    throw new Error(r.value);
                            }
                            return true;
                        },
                    };

                    if (isDelegate) {
                        handler.apply = function (target, thisArg, argumentsList) {
                            const r = invokeDotNetMethod(target, '', JSON.stringify(argumentsList.map(function (x) { return conv(x); })));
                            switch (r.type) {
                                case INTEROP_RESULT.ERROR:
                                    throw new Error(r.value);
                                case INTEROP_RESULT.OBJECT:
                                    return r.value;
                            }
                        };
                    }

                    return new Proxy(o, handler);
                };

                function getDotNetMember(managedObject, name) {
                    const str_result = _getMemberCallback(managedObject.id, name);
                    return eval(str_result);
                };

                function invokeDotNetMethod(managedObject, name, args) {
                    const str_result = _invokeMethodCallback(managedObject.id, name, args);
                    return eval(str_result);
                };

                function setDotNetProperty(managedObject, name, value) {
                    const str_result = _setPropertyCallback(managedObject.id, name, value);
                    return eval(str_result);
                };

                function addDotNetEventListener(managedObject, event, handler) {
                    const str_result = _addEventListenerCallback(managedObject.id, event, handler, true);
                    return eval(str_result);
                };

                function removeDotNetEventListener(managedObject, event, handler) {
                    const str_result = _addEventListenerCallback(managedObject.id, event, handler, false);
                    return eval(str_result);
                };

                function getOrCreateId(obj) {
                    if (!_objToId.has(obj)) {
                        const id = (_id++).toString();
                        _objToId.set(obj, id);
                        _idToObj.set(id, obj);
                    }

                    return _objToId.get(obj);
                };

                function isDOMCollection(v) {
                    return v instanceof HTMLCollection || v instanceof NodeList;
                };

                function conv(v) {
                    if (v instanceof Document) {
                        return { Type: JSTYPE.HTMLDOCUMENT };
                    } else if (v instanceof Window) {
                        return { Type: JSTYPE.HTMLWINDOW };
                    } else if (v instanceof HTMLElement) {
                        return { Type: JSTYPE.HTMLELEMENT, Value: getOrCreateId(v) };
                    } else if (isDOMCollection(v)) {
                        return { Type: JSTYPE.HTMLCOLLECTION, Value: getOrCreateId(v) };
                    } else if (typeof v === 'number') {
                        if (Number.isInteger(v))
                            return { Type: JSTYPE.INTEGER, Value: v.toString() };
                        else
                            return { Type: JSTYPE.DOUBLE, Value: v.toString() };
                    } else if (typeof v === 'string') {
                        return { Type: JSTYPE.STRING, Value: v };
                    } else if (typeof v === 'boolean') {
                        return { Type: JSTYPE.BOOLEAN, Value: v.toString() };
                    } else if (v === null || v === undefined) {
                        return { Type: JSTYPE.VOID };
                    } else if (typeof v === 'object' || typeof v === 'function') {
                        return { Type: JSTYPE.OBJECT, Value: getOrCreateId(v) };
                    } else {
                        return { Type: JSTYPE.ERROR, Value: 'An unexpected error occurred' };
                    }
                };

                function error(message) {
                    return { Type: JSTYPE.ERROR, Value: message };
                };

                return {
                    initialize: function (getMemberCallback, setPropertyCallback, invokeMethodCallback, addEventListenerCallback) {
                        if (_isInitialized) {
                            throw new Error('browserService can only be initialized once.');
                        }
                        _isInitialized = true;
                        _getMemberCallback = getMemberCallback;
                        _setPropertyCallback = setPropertyCallback;
                        _invokeMethodCallback = invokeMethodCallback;
                        _addEventListenerCallback = addEventListenerCallback;
                    },
                    callScriptableObjectEvent: function (scriptableObjectName, eventName, passedArgs) {
                        const scriptableObj = window[scriptableObjectName];
                        if (scriptableObj && scriptableObj[eventName]) {
                            scriptableObj[eventName].apply(scriptableObj, passedArgs);
                        }
                    },
                    invoke: function (instance, name, ...args) {
                        checkInitialized();
                        const m = instance[name];
                        if (m) {
                            try {
                                const r = m.call(instance, ...args);
                                return JSON.stringify(conv(r));
                            } catch (err) {
                                return JSON.stringify(error(err.message));
                            }
                        } else {
                            return JSON.stringify(error(`The method '${name}' is not defined.`));
                        }
                    },
                    invokeSelf: function (f, ...args) {
                        checkInitialized();
                        if (typeof f === 'function') {
                            try {
                                const r = f.call(null, ...args);
                                return JSON.stringify(conv(r));
                            } catch (err) {
                                return JSON.stringify(error(err.message));
                            }
                        } else {
                            return JSON.stringify(error("'InvokeSelf' can only be called on a 'function'."));
                        }
                    },
                    getProperty: function (instance, name) {
                        checkInitialized();
                        try {
                            return JSON.stringify(conv(instance[name]));
                        } catch (err) {
                            return JSON.stringify(error(err.message));
                        }
                    },
                    setProperty: function (instance, name, value) {
                        checkInitialized();
                        try {
                            instance[name] = value;
                            return JSON.stringify(conv(undefined));
                        } catch (err) {
                            return JSON.stringify(error(err.message));
                        }
                    },
                    getObject: function (id) {
                        checkInitialized();
                        return _idToObj.get(id);
                    },
                    releaseObject: function (id) {
                        checkInitialized();
                        if (_idToObj.has(id)) {
                            const o = _idToObj.get(id);
                            _objToId.delete(o);
                            _idToObj.delete(id);
                        }
                    },
                    registerManagedObject: function (isDelegate) {
                        checkInitialized();
                        const id = (_id++).toString();
                        const managedObject = createManagedObject(id, isDelegate);
                        _objToId.set(managedObject, id);
                        _idToObj.set(id, managedObject);
                        return id;
                    },
                };
            }))(),
            inputManager: _inputManager,
            image: Object.freeze({
                create: function (id, imgId, parentId) {
                    const parent = document.getElementById(parentId);
                    if (!parent) return;

                    const element = createLayoutElement('div', id, parent.windowid);

                    const img = createVisualElement('img', imgId, parent.windowid);
                    img.classList.add(CSS_CLASS.IMAGE);
                    img.setAttribute('draggable', false);
                    img.setAttribute('alt', ' ');
                    img.style.display = 'none';
                    img.addEventListener('load', function (e) {
                        e.currentTarget.style.display = '';
                        _callbacks.imageLoad(id);
                    })
                    img.addEventListener('error', function (e) {
                        e.currentTarget.style.display = 'none';
                        _callbacks.imageError(id);
                    });

                    element.appendChild(img);
                    parent.appendChild(element);
                },
                getNaturalWidth: function (id) {
                    const img = document.getElementById(id);
                    if (img) {
                        return img.naturalWidth;
                    }
                    return 0.0;
                },
                getNaturalHeight: function (id) {
                    const img = document.getElementById(id);
                    if (img) {
                        return img.naturalHeight;
                    }
                    return 0.0;
                },
            }),
            writeableImage: Object.freeze((function () {
                function createRenderData(canvas) {
                    let _imageData = null;
                    let _context = canvas.getContext('2d');

                    // The simulator needs to render the frames asynchronously. This token 
                    // is used to make sure old frames don't override newer frames.
                    let _blitToken = 0;

                    return Object.freeze({
                        context: _context,
                        getImageData: function (width, height) {
                            if (width === 0 || height === 0) {
                                _imageData = null;
                                return null;
                            }

                            if (_imageData === null || _imageData.width !== width || _imageData.height !== height) {
                                _imageData = _context.createImageData(width, height);
                            }

                            return _imageData;
                        },
                        nextBlitToken: function () {
                            return ++_blitToken;
                        },
                        isCurrentBlit: function (token) {
                            return token === _blitToken;
                        },
                    });
                }

                function fromBase64(base64) {
                    if (typeof Uint8Array.fromBase64 === 'function') {
                        return Uint8Array.fromBase64(base64);
                    }

                    const binary = atob(base64);
                    const length = binary.length;
                    const bytes = new Uint8Array(length);
                    for (let i = 0; i < length; i++) {
                        bytes[i] = binary.charCodeAt(i);
                    }
                    return bytes;
                }

                async function inflate(compressed) {
                    const buffer = await new Response(
                        new Blob([compressed]).stream().pipeThrough(new DecompressionStream('deflate-raw'))
                    ).arrayBuffer();
                    return new Uint8Array(buffer);
                }

                return {
                    create: function (id, canvasId, parentId) {
                        const parent = document.getElementById(parentId);
                        if (!parent) return;

                        const element = createLayoutElement('div', id, parent.windowid);
                        const canvas = createVisualElement('canvas', canvasId, parent.windowid);
                        canvas.classList.add(CSS_CLASS.WRITEABLEIMAGE);

                        Object.defineProperty(canvas, 'renderData', {
                            value: createRenderData(canvas),
                            writable: false,
                            configurable: true,
                        });

                        element.appendChild(canvas);
                        parent.appendChild(element);
                    },
                    transferBytesBase64: async function (id, base64, width, height) {
                        const canvas = document.getElementById(id);
                        if (!canvas) return;
                        const renderData = canvas.renderData;
                        const token = renderData.nextBlitToken();
                        const bytes = await inflate(fromBase64(base64));
                        if (!renderData.isCurrentBlit(token)) return;
                        if (canvas.width !== width) canvas.width = width;
                        if (canvas.height !== height) canvas.height = height;
                        const imageData = renderData.getImageData(width, height);
                        if (imageData) {
                            imageData.data.set(bytes);
                            renderData.context.putImageData(imageData, 0, 0);
                        }
                    },
                };
            })()),
            textviewManager: Object.freeze((function () {
                function getSelectionLength(view) {
                    return view.selectionEnd - view.selectionStart;
                };

                function getCaretPosition(view) {
                    return view.selectionDirection === 'forward' ? view.selectionEnd : view.selectionStart;
                };

                function isNewLineChar(c) {
                    return c === '\n' || c === '\r';
                };

                function navigateInDirection(view, e) {
                    return true;
                };

                function navigateByPage(view, e) {
                    // In Chrome, navigation with PageUp and PageDown does not work when overflow is set to 'hidden',
                    // so we manually update the cursor position here.

                    if (e.ctrlKey) {
                        return false;
                    }

                    if (e.key === 'PageDown') {
                        if (getCaretPosition(view) < view.value.length || (!e.shiftKey && getSelectionLength(view) > 0)) {
                            const start = e.shiftKey ? (view.selectionDirection === 'forward' ? view.selectionStart : view.selectionEnd) : view.value.length;
                            const end = view.value.length;
                            view.setSelectionRange(start, end, 'forward');
                            view.scrollTo(view.scrollWidth, view.scrollHeight);
                            return true;
                        }
                    } else {
                        if (getCaretPosition(view) > 0 || (!e.shiftKey && getSelectionLength(view) > 0)) {
                            const start = 0;
                            const end = e.shiftKey ? (view.selectionDirection === 'forward' ? view.selectionStart : view.selectionEnd) : 0;
                            view.setSelectionRange(start, end, 'backward');
                            view.scrollTo(0, 0);
                            return true;
                        }
                    }

                    return false;
                };

                function navigateToStart(view, e) {
                    if (!e.shiftKey && getSelectionLength(view) > 0) {
                        return true;
                    }

                    const caretIndex = getCaretPosition(view);
                    return caretIndex > 0 && (e.ctrlKey || !isNewLineChar(view.value[caretIndex - 1]));
                };

                function navigateToEnd(view, e) {
                    if (!e.shiftKey && getSelectionLength(view) > 0) {
                        return true;
                    }

                    const caretIndex = getCaretPosition(view);
                    return caretIndex < view.value.length && (e.ctrlKey || !isNewLineChar(view.value[caretIndex]));
                };

                function handleTab(view, e) {
                    if (view.getAttribute('data-acceptstab') === 'true' &&
                        (getSelectionLength(view) > 0 || view.maxLength < 0 || view.value.length < view.maxLength)) {
                        e.preventDefault();
                        view.setRangeText('\t', view.selectionStart, view.selectionEnd, 'end');
                        return true;
                    }

                    return false;
                };

                return {
                    createTextView: function (id, parentId) {
                        const parent = document.getElementById(parentId);
                        if (!parent) return;

                        const view = createLayoutElement('textarea', id, parent.windowid);
                        view.classList.add(CSS_CLASS.TEXTBOXVIEW);

                        view.setAttribute('tabindex', -1);

                        view.addEventListener('input', function (e) {
                            _callbacks.textViewManagerInput(id);
                        });

                        view.addEventListener('scroll', function (e) {
                            _callbacks.textViewManagerScroll(id);
                        });

                        view.addEventListener('selectionchange', function (e) {
                            _callbacks.textViewManagerSelectionChange(id);
                        });

                        view.addEventListener('paste', function (e) {
                            if (this.getAttribute('data-acceptsreturn') === 'false') {
                                const text = e.clipboardData.getData('text/plain');

                                if (text.indexOf('\n') !== -1 || text.indexOf('\r') !== -1) {
                                    e.preventDefault();

                                    const newText = text.replace(/[\r\n]+/g, '');
                                    document.execCommand('insertText', false, newText);

                                    // Scroll to the cursor position
                                    this.blur();
                                    this.focus();
                                }
                            }
                        });

                        parent.appendChild(view);
                    },
                    createPasswordView: function (id, parentId) {
                        const parent = document.getElementById(parentId);
                        if (!parent) return;

                        const view = createLayoutElement('input', id, parent.windowid);
                        view.classList.add(CSS_CLASS.PASSWORDBOXVIEW);

                        view.setAttribute('type', 'password');
                        view.setAttribute('tabindex', -1);

                        view.addEventListener('input', function (e) {
                            _callbacks.textViewManagerInput(id);
                        });

                        view.addEventListener('scroll', function (e) {
                            _callbacks.textViewManagerScroll(id);
                        });

                        parent.appendChild(view);
                    },
                    onKeyDownNative: function (id, e) {
                        const view = document.getElementById(id);
                        if (!view) return false;

                        switch (e.key.toLowerCase()) {
                            case 'arrowleft':
                            case 'arrowright':
                            case 'arrowdown':
                            case 'arrowup':
                                return navigateInDirection(view, e);
                            case 'pagedown':
                            case 'pageup':
                                return navigateByPage(view, e);
                            case 'home':
                                return navigateToStart(view, e);
                            case 'end':
                                return navigateToEnd(view, e);
                            case 'delete':
                                return getCaretPosition(view) < view.value.length || getSelectionLength(view) > 0;
                            case 'backspace':
                                return getCaretPosition(view) > 0 || getSelectionLength(view) > 0;
                            case 'c':
                            case 'x':
                                return e.ctrlKey && getSelectionLength(view) > 0;
                            case 'a':
                                return e.ctrlKey && getSelectionLength(view) < view.value.length;
                            case 'v':
                            case 'y':
                            case 'z':
                                return e.ctrlKey;
                            case 'tab':
                                return handleTab(view, e);
                            default:
                                return false;
                        }
                    },
                    handleKeyDownFromSimulator: function (id) {
                        const view = document.getElementById(id);
                        if (!view) return;
                        view.addEventListener('keydown', function (e) {
                            const acceptsReturn = this.getAttribute('data-acceptsreturn');
                            let maxLength = this.getAttribute('maxlength');
                            const acceptsTab = this.getAttribute('data-acceptstab');

                            if (maxLength == null) maxLength = 0;
                            if (e.keyCode === 13) {
                                if (acceptsReturn !== 'true') {
                                    e.preventDefault();
                                    return false;
                                }
                            }

                            const isAddingTabulation = e.keyCode === 9 && acceptsTab === 'true';
                            if ((isAddingTabulation || e.keyCode === 13 || e.keyCode === 32 || e.keyCode > 47) && maxLength != 0) {
                                let text = this.value;
                                if (!acceptsReturn) {
                                    text = text.replace('\n', '').replace('\r', '');
                                }

                                let correctionDueToNewLines = 0;
                                if (e.keyCode === 13) {
                                    ++correctionDueToNewLines; // Because adding a new line takes 2 characters instead of 1.
                                }
                                if (text.length + correctionDueToNewLines >= maxLength) {
                                    if (!window.getSelection().toString()) {
                                        e.preventDefault();
                                        return false;
                                    }
                                }
                            }

                            if (isAddingTabulation) {
                                // We need to add '\t' where the cursor is, prevent the event
                                // (which would change focus), and dispatch the text-changed event.
                                let sel, range;
                                if (window.getSelection) {
                                    sel = window.getSelection();
                                    if (sel.rangeCount) {
                                        range = sel.getRangeAt(0);
                                        range.deleteContents();
                                        range.insertNode(document.createTextNode('\t'));
                                        sel.collapseToEnd();
                                        range.collapse(false); // For IE
                                    }
                                } else if (document.selection && document.selection.createRange) {
                                    range = document.selection.createRange();
                                    range.text = '\t';
                                    document.selection.collapseToEnd();
                                }

                                e.preventDefault();
                                return false;
                            }
                        }, false);
                    },
                    getSelectionStart: function (id) {
                        const view = document.getElementById(id);
                        if (view) {
                            return view.selectionStart;
                        }
                        return 0;
                    },
                    setSelectionStart: function (id, start) {
                        const view = document.getElementById(id);
                        if (view) {
                            view.setSelectionRange(start, start + view.selectionEnd - view.selectionStart, 'forward');
                        }
                    },
                    getSelectionLength: function (id) {
                        const view = document.getElementById(id);
                        if (view) {
                            return view.selectionEnd - view.selectionStart;
                        }
                        return 0;
                    },
                    setSelectionLength: function (id, length) {
                        const view = document.getElementById(id);
                        if (view) {
                            view.setSelectionRange(view.selectionStart, view.selectionStart + length, 'forward');
                        }
                    },
                    setSelectionRange: function (id, start, end) {
                        const view = document.getElementById(id);
                        if (view) {
                            view.setSelectionRange(start, end);
                        }
                    },
                    select: function (id) {
                        const view = document.getElementById(id);
                        if (view) {
                            view.select();
                        }
                    },
                    getSelectedText: function (id) {
                        const view = document.getElementById(id);
                        if (view) {
                            return view.value.substring(view.selectionStart, view.selectionEnd);
                        }
                        return '';
                    },
                    setSelectedText: function (id, text) {
                        const view = document.getElementById(id);
                        if (view) {
                            view.setRangeText(text, view.selectionStart, view.selectionEnd, 'end');
                        }
                    },
                };
            })()),
            richTextViewManager: Object.freeze((function () {
                const ACCEPTS_TAB_ATTR = 'data-acceptstab';
                const ACCEPTS_RETURN_ATTR = 'data-acceptsreturn';
                const Options = createOptions();
                const instances = new Map();

                function createOptions() {
                    const Parchment = Quill.import('parchment');
                    const Delta = Quill.import('delta');
                    const Keyboard = Quill.import('modules/keyboard');

                    // Essential formats
                    const Block = Quill.import('blots/block');
                    const Break = Quill.import('blots/break');
                    const Container = Quill.import('blots/container');
                    const Cursor = Quill.import('blots/cursor');
                    const Inline = Quill.import('blots/inline');
                    const Scroll = Quill.import('blots/scroll');
                    const Text = Quill.import('blots/text');

                    const IMAGE_ORIG_SRC = 'data-originalsrc';
                    const IMAGE_OBJECT_FIT = 'data-objectfit';
                    const _originalSourceMap = new WeakMap();
                    class ExtendedImage extends Quill.import('formats/image') {
                        static blotName = 'image';
                        static tagName = 'IMG';

                        static formats(domNode) {
                            const formats = super.formats(domNode);
                            formats[IMAGE_OBJECT_FIT] = domNode.style.objectFit;
                            return formats;
                        }

                        static value(domNode) {
                            if (_originalSourceMap.has(domNode)) {
                                return _originalSourceMap.get(domNode);
                            }
                            return super.value(domNode);
                        }

                        format(name, value) {
                            if (name === IMAGE_ORIG_SRC) {
                                if (value) {
                                    _originalSourceMap.set(this.domNode, value);
                                } else {
                                    _originalSourceMap.delete(this.domNode);
                                }
                            } else if (name === IMAGE_OBJECT_FIT) {
                                if (value) {
                                    this.domNode.style.objectFit = value;
                                } else {
                                    this.domNode.style.objectFit = '';
                                }
                            } else {
                                super.format(name, value);
                            }
                        }
                    }

                    // TextElement properties
                    const Spacing = new Parchment.StyleAttributor('spacing', 'letter-spacing', {
                        scope: Parchment.Scope.INLINE_ATTRIBUTE
                    });
                    const Font = new Parchment.StyleAttributor('font', 'font-family', {
                        scope: Parchment.Scope.INLINE_ATTRIBUTE
                    });
                    const Size = new Parchment.StyleAttributor('size', 'font-size', {
                        scope: Parchment.Scope.INLINE_ATTRIBUTE
                    });
                    const Style = new Parchment.StyleAttributor('style', 'font-style', {
                        scope: Parchment.Scope.INLINE_ATTRIBUTE,
                        whitelist: ['normal', 'oblique', 'italic']
                    });
                    const Weight = new Parchment.StyleAttributor('weight', 'font-weight', {
                        scope: Parchment.Scope.INLINE_ATTRIBUTE,
                        whitelist: ['100', '200', '300', '350', '400', '500', '600', '700', '800', '900', '950']
                    });
                    const Color = new Parchment.StyleAttributor('color', 'color', {
                        scope: Parchment.Scope.INLINE_ATTRIBUTE
                    });
                    const Decoration = new Parchment.StyleAttributor('decoration', 'text-decoration', {
                        scope: Parchment.Scope.INLINE_ATTRIBUTE,
                        whitelist: ['none', 'underline', 'line-through', 'overline']
                    });

                    // Block properties
                    const Height = new Parchment.StyleAttributor('lineheight', 'line-height', {
                        scope: Parchment.Scope.BLOCK
                    });
                    const Align = new Parchment.StyleAttributor('align', 'text-align', {
                        scope: Parchment.Scope.BLOCK,
                        whitelist: ['start', 'center', 'end', 'justify']
                    });

                    const registry = new Parchment.Registry();
                    registry.register(
                        Scroll,
                        Block,
                        Break,
                        Container,
                        Cursor,
                        Inline,
                        Text,
                        ExtendedImage,
                        Spacing,
                        Font,
                        Size,
                        Style,
                        Weight,
                        Color,
                        Decoration,
                        Height,
                        Align
                    );

                    return {
                        registry,
                        modules: {
                            keyboard: {
                                bindings: {
                                    tab: {
                                        key: 'Tab',
                                        handler: function (range, context) {
                                            if (acceptsTab(this.quill.container)) {
                                                return Keyboard.DEFAULTS.bindings['tab'].handler.apply(this, [range, context]);
                                            }
                                            return false;
                                        },
                                    },
                                    'remove tab': {
                                        key: 'Tab',
                                        shiftKey: true,
                                        handler: function (range, context) {
                                            if (acceptsTab(this.quill.container)) {
                                                return Keyboard.DEFAULTS.bindings['remove tab'].handler.apply(this, [range, context]);
                                            }
                                            return false;
                                        },
                                    },
                                    enter: {
                                        key: 'Enter',
                                        shiftKey: null,
                                        handler: function (range, context) {
                                            if (acceptsReturn(this.quill.container)) {
                                                const lineFormats = Object.keys(context.format).reduce(
                                                    (formats, format) => {
                                                        if (this.quill.scroll.query(format, Parchment.Scope.BLOCK) &&
                                                            !Array.isArray(context.format[format])) {
                                                            formats[format] = context.format[format];
                                                        }
                                                        return formats;
                                                    },
                                                    {});
                                                const delta = new Delta()
                                                    .retain(range.index)
                                                    .delete(range.length)
                                                    .insert('\n', lineFormats);
                                                this.quill.updateContents(delta, Quill.sources.USER);
                                                this.quill.setSelection(range.index + 1, Quill.sources.SILENT);
                                                this.quill.focus();

                                                Object.keys(context.format).forEach(name => {
                                                    if (lineFormats[name] != null) return;
                                                    if (Array.isArray(context.format[name])) return;
                                                    if (name === 'code' || name === 'link') return;
                                                    this.quill.format(name, context.format[name], Quill.sources.USER);
                                                });
                                            }
                                            return false;
                                        },
                                    },
                                    bold: {
                                        key: 'b',
                                        ctrlKey: true,
                                        handler: function (range, context) {
                                            this.quill.format('weight', this.quill.getFormat().weight > 600 ? '' : '700');
                                        },
                                    },
                                    italic: {
                                        key: 'i',
                                        ctrlKey: true,
                                        handler: function (range, context) {
                                            this.quill.format('style', this.quill.getFormat().style === 'italic' ? '' : 'italic');
                                        },
                                    },
                                    underline: {
                                        key: 'u',
                                        ctrlKey: true,
                                        handler: function (range, context) {
                                            this.quill.format('decoration', this.quill.getFormat().decoration === 'underline' ? '' : 'underline');
                                        },
                                    },
                                }
                            }
                        }
                    };
                }

                function acceptsTab(view) { return view.getAttribute(ACCEPTS_TAB_ATTR) === 'true'; }

                function acceptsReturn(view) { return view.getAttribute(ACCEPTS_RETURN_ATTR) === 'true'; }

                function isNewLineChar(c) { return c === '\n' || c === '\r'; };

                function getView(id) { return instances.get(id); }

                function getLength(ql) { return Math.max(0, ql.getLength() - 1); }

                function getSelectionLength(ql) {
                    const selection = ql.getSelection();
                    if (selection) {
                        return selection.length;
                    }
                    return 0;
                }

                function getSelectionDirection() {
                    const selection = document.getSelection();
                    const position = selection.anchorNode.compareDocumentPosition(selection.focusNode);
                    if (position === 0) {
                        return selection.anchorOffset > selection.focusOffset ? 'backward' : 'forward';
                    } else if (position === Node.DOCUMENT_POSITION_PRECEDING) {
                        return 'backward';
                    } else {
                        return 'forward';
                    }
                }

                function getCaretPosition(ql) {
                    const selection = ql.getSelection();
                    if (selection) {
                        if (selection.length === 0) {
                            return selection.index;
                        }
                        return getSelectionDirection() === 'forward' ? selection.index + selection.length : selection.index;
                    }
                    return 0;
                }

                function navigateInDirection(ql, e) {
                    return true;
                }

                function navigateByPage(ql, e) {
                    if (e.ctrlKey) return false;

                    if (e.key === 'PageDown') {
                        if (getCaretPosition(ql) < getLength(ql) || (!e.shiftKey && getSelectionLength(ql) > 0)) {
                            return true;
                        }
                    } else {
                        if (getCaretPosition(ql) > 0 || (!e.shiftKey && getSelectionLength(ql) > 0)) {
                            return true;
                        }
                    }

                    return false;
                }

                function navigateToStart(ql, e) {
                    if (!e.shiftKey && getSelectionLength(ql) > 0) {
                        return true;
                    }

                    const caretIndex = getCaretPosition(ql);
                    return caretIndex > 0 && (e.ctrlKey || !isNewLineChar(ql.getText(caretIndex - 1, 1)));
                }

                function navigateToEnd(ql, e) {
                    if (!e.shiftKey && getSelectionLength(ql) > 0) {
                        return true;
                    }

                    const caretIndex = getCaretPosition(ql);
                    return caretIndex < getLength(ql) && (e.ctrlKey || !isNewLineChar(ql.getText(caretIndex, 1)));
                }

                return {
                    createView: function (id, parentId) {
                        const parent = document.getElementById(parentId);
                        if (!parent) return;

                        const view = createLayoutElement('div', id, parent.windowid);
                        instances.set(id, view);

                        view.addEventListener('scroll', function (e) { _callbacks.richTextViewManagerScroll(this.id); });
                        view.addEventListener('focus', function (e) {
                            setTimeout(function (thisArg) {
                                if (document.activeElement === thisArg) {
                                    const ql = Quill.find(thisArg);
                                    if (ql) {
                                        ql.focus();
                                    }
                                }
                            }, 0, this);
                        });

                        const ql = new Quill(view, Options);

                        // We cannot use the 'selection-change' event because it does not fire
                        // when the user types in the editor.
                        ql.on('editor-change', function (eventName, ...args) {
                            if (eventName === 'selection-change') {
                                const range = args[0];
                                if (range) {
                                    _callbacks.richTextViewManagerSelectionChange(id, range.index, range.length);
                                }
                            }
                        });
                        ql.on('text-change', function (delta, oldDelta, source) {
                            if (source === Quill.sources.USER) {
                                _callbacks.richTextViewManagerContentChange(id);
                            }
                        });

                        parent.appendChild(view);
                    },
                    deleteView: function (id) {
                        instances.delete(id);
                    },
                    setAcceptsTab: function (id, value) {
                        const view = document.getElementById(id);
                        if (view) {
                            view.setAttribute(ACCEPTS_TAB_ATTR, value);
                        }
                    },
                    setAcceptsReturn: function (id, value) {
                        const view = document.getElementById(id);
                        if (view) {
                            view.setAttribute(ACCEPTS_RETURN_ATTR, value);
                        }
                    },
                    measureView: function (id, maxWidth, maxHeight) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return '0|0';

                        const root = ql.root;

                        root.style.width = 'max-content';
                        root.style.height = 'auto';
                        if (maxWidth >= 0) {
                            root.style.maxWidth = maxWidth + 'px';
                        }
                        if (maxHeight >= 0) {
                            root.style.maxHeight = maxHeight + 'px';
                        }

                        const size = root.scrollWidth + '|' + root.scrollHeight;

                        root.style.width = '';
                        root.style.height = '';
                        root.style.maxWidth = '';
                        root.style.maxHeight = '';

                        return size;
                    },
                    onKeyDownNative: function (id, e) {
                        const view = document.getElementById(id);
                        if (!view) return false;

                        const ql = Quill.find(view);
                        if (!ql) return false;

                        switch (e.key.toLowerCase()) {
                            case 'arrowleft':
                            case 'arrowright':
                            case 'arrowdown':
                            case 'arrowup':
                                return navigateInDirection(ql, e);
                            case 'pagedown':
                            case 'pageup':
                                return navigateByPage(ql, e);
                            case 'home':
                                return navigateToStart(ql, e);
                            case 'end':
                                return navigateToEnd(ql, e);
                            case 'delete':
                                return getCaretPosition(ql) < getLength(ql) || getSelectionLength(ql) > 0;
                            case 'backspace':
                                return getCaretPosition(ql) > 0 || getSelectionLength(ql) > 0;
                            case 'c':
                            case 'x':
                                return e.ctrlKey && getSelectionLength(ql) > 0;
                            case 'a':
                                return e.ctrlKey && getSelectionLength(ql) < getLength(ql);
                            case 'v':
                            case 'y':
                            case 'z':
                                return e.ctrlKey;
                            case 'tab':
                                return acceptsTab(view);
                            default:
                                return false;
                        }
                    },
                    getContentLength: function (id) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return 0;

                        return ql.getLength();
                    },
                    getSelectedText: function (id) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return;

                        const selection = ql.getSelection();
                        if (selection) {
                            return ql.getText(selection);
                        }
                        return '';
                    },
                    setSelectedText: function (id, text) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return;

                        const selection = ql.getSelection();
                        if (selection) {
                            if (text.length > 0) {
                                if (selection.length > 0) {
                                    ql.deleteText(selection.index, selection.length, Quill.sources.SILENT);
                                }
                                ql.insertText(selection.index, text, Quill.sources.API);
                            } else if (selection.length > 0) {
                                ql.deleteText(selection.index, selection.length, Quill.sources.API);
                            }
                        } else if (text.length > 0) {
                            ql.insertText(0, text, Quill.sources.API);
                        }
                    },
                    select: function (id, start, length) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return;

                        ql.setSelection(start, length, Quill.sources.API);
                    },
                    selectAll: function (id) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return;

                        ql.setSelection(0, ql.getLength(), Quill.sources.API);
                    },
                    getContents: function (id, start, length) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return '[]';

                        const contents = ql.getContents(start, length);
                        return JSON.stringify(contents.ops);
                    },
                    setContents: function (id, delta) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return;

                        ql.setContents(delta, Quill.sources.API);
                    },
                    updateContents: function (id, delta) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return;

                        ql.updateContents(delta, Quill.sources.API);
                    },
                    enable: function (id, enable) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return;

                        ql.enable(enable);
                    },
                    format: function (id, property, value) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return;

                        ql.format(property, value, Quill.sources.API);
                    },
                    getFormat: function (id, property) {
                        const ql = Quill.find(getView(id));
                        if (!ql) return null;

                        const format = ql.getFormat();
                        if (!format) return null;

                        const f = format[property];
                        if (typeof f === 'string') {
                            return f;
                        }
                        return null;
                    },
                };
            })()),
            resizeObserver: Object.freeze((function () {
                const _observer = new ResizeObserver(onResize);
                const _observedElements = new Map();

                function onResize(entries) {
                    for (const entry of entries) {
                        const id = entry.target.id;

                        if (_observedElements.get(id) !== entry.target) {
                            continue;
                        }

                        _callbacks.resizeObserverSizeChange(id, entry.contentRect.width, entry.contentRect.height);
                    }
                }

                return {
                    observe: function (id) {
                        const element = document.getElementById(id);
                        if (element && element.id) {
                            _observedElements.set(element.id, element);
                            _observer.observe(element);
                        }
                    },
                    unobserve: function (id) {
                        const element = _observedElements.get(id);
                        if (_observedElements.delete(id)) {
                            _observer.unobserve(element);
                        }
                    },
                };
            })()),
            dispatcher: Object.freeze((function () {
                const _dispatchers = new Map();
                let _id = 0;

                function computeDelay(tickRate) {
                    if (tickRate > 0) {
                        return 1000 / tickRate;
                    } else if (tickRate === 0) {
                        return 1000;
                    } else {
                        return 1;
                    }
                }

                return {
                    create: function (callback) {
                        const dispatcher = (function () {
                            let _delay = computeDelay(60);
                            let _intervalID = setInterval(callback, _delay);

                            return {
                                setTickRate: function (tickRate) {
                                    const delay = computeDelay(tickRate);
                                    if (_delay !== delay) {
                                        _delay = delay;
                                        clearInterval(_intervalID);
                                        _intervalID = setInterval(callback, _delay);
                                    }
                                }
                            };
                        })();

                        const id = (_id++).toString();
                        _dispatchers.set(id, dispatcher);
                        return id;
                    },
                    setTickRate: function (dispatcherId, tickRate) {
                        const dispatcher = _dispatchers.get(dispatcherId);
                        if (dispatcher) {
                            dispatcher.setTickRate(tickRate);
                        }
                    },
                };
            })()),
            clipboard: Object.freeze((function () {
                return {
                    isSupported: function () {
                        return !!navigator.clipboard;
                    },
                    setText: function (text, callback) {
                        if (!this.isSupported()) {
                            callback(false);
                            return;
                        }
                        navigator.clipboard.writeText(text)
                            .then(() => callback(true), () => callback(false));
                    },
                    getText: function (callback) {
                        if (!this.isSupported()) {
                            callback('', false);
                            return;
                        }
                        navigator.clipboard.readText()
                            .then(text => callback(text, true), () => callback('', false));
                    },
                    containsText: function (callback) {
                        if (!this.isSupported()) {
                            callback(false);
                            return;
                        }
                        navigator.clipboard.readText().then(text => callback(!!text), () => callback(false));
                    },
                };
            })()),
            host: Object.freeze((function () {
                return {
                    get origin() {
                        return window.location.origin;
                    },
                    get zoomFactor() {
                        return window.devicePixelRatio;
                    },
                    get isFullscreen() {
                        return window.innerHeight === screen.height;
                    },
                    set isFullscreen(value) {
                        if (value) {
                            const element = document.body;
                            const requestFullscreen = element.requestFullscreen || element.webkitRequestFullscreen;
                            if (requestFullscreen) {
                                requestFullscreen.call(element);
                            }
                        } else {
                            const element = document.fullscreenElement || document.webkitFullscreenElement;
                            if (element) {
                                const exitFullscreen = document.exitFullscreen || document.webkitExitFullscreen;
                                if (exitFullscreen) {
                                    exitFullscreen.call(document);
                                }
                            }
                        }
                    },
                    get navigationState() {
                        let hash = decodeURIComponent(window.location.hash);
                        if (hash.length > 0 && hash[0] == '#') {
                            hash = hash.slice(1);
                        }
                        return hash;
                    },
                    set navigationState(value) {
                        window.location.hash = value;
                    },
                }
            })()),
            visualBrush: Object.freeze((function () {
                return {
                    createRenderArea: function (id, parentId) {
                        const parent = document.getElementById(parentId);
                        if (parent) {
                            const renderArea = document.createElement('div');
                            renderArea.id = id;
                            renderArea.style.position = 'absolute';
                            renderArea.style.opacity = '0';
                            renderArea.style.left = '-100000px';
                            renderArea.style.top = '-100000px';
                            parent.appendChild(renderArea);
                            return true;
                        }
                        return false;
                    },
                    create: async function (id, pixelRatio, callback) {
                        const element = document.getElementById(id);
                        if (!element) {
                            callback('');
                            return;
                        }

                        let blob = null;
                        const unfreeze = _nativeScroll.api.freeze(element);
                        try {
                            blob = await htmlToImage.toBlob(element, {
                                width: element.scrollWidth,
                                height: element.scrollHeight,
                                pixelRatio: pixelRatio,
                                style: {
                                    position: 'static',
                                },
                            });
                        } catch (error) {
                        } finally {
                            unfreeze();
                        }

                        if (blob) {
                            callback(URL.createObjectURL(blob));
                        } else {
                            callback('');
                        }
                    },
                }
            })()),
        };
    })()),
    writable: false,
    configurable: false,
});

