#!/usr/bin/env python3
"""Own the clipboard on a private test display until terminated; no desktop input."""
import ctypes as C
import ctypes.util
import sys


def main():
    text = sys.stdin.buffer.read()
    x = C.CDLL(ctypes.util.find_library('X11'))
    Display = C.c_void_p
    Window = C.c_ulong
    x.XOpenDisplay.argtypes = [C.c_char_p]; x.XOpenDisplay.restype = Display
    x.XDefaultRootWindow.argtypes = [Display]; x.XDefaultRootWindow.restype = Window
    x.XCreateSimpleWindow.argtypes = [Display, Window, C.c_int, C.c_int, C.c_uint, C.c_uint, C.c_uint, C.c_ulong, C.c_ulong]
    x.XCreateSimpleWindow.restype = Window
    x.XInternAtom.argtypes = [Display, C.c_char_p, C.c_int]; x.XInternAtom.restype = Window
    x.XSetSelectionOwner.argtypes = [Display, Window, Window, C.c_ulong]
    x.XChangeProperty.argtypes = [Display, Window, Window, Window, C.c_int, C.c_int, C.c_void_p, C.c_int]
    x.XFlush.argtypes = [Display]

    class Request(C.Structure):
        _fields_ = [('type', C.c_int), ('serial', C.c_ulong), ('send_event', C.c_int), ('display', Display),
                    ('owner', Window), ('requestor', Window), ('selection', Window), ('target', Window),
                    ('property', Window), ('time', C.c_ulong)]
    class Selection(C.Structure):
        _fields_ = [('type', C.c_int), ('serial', C.c_ulong), ('send_event', C.c_int), ('display', Display),
                    ('requestor', Window), ('selection', Window), ('target', Window), ('property', Window), ('time', C.c_ulong)]
    class Event(C.Union):
        _fields_ = [('type', C.c_int), ('request', Request), ('selection', Selection), ('pad', C.c_long * 24)]

    x.XNextEvent.argtypes = [Display, C.POINTER(Event)]
    x.XSendEvent.argtypes = [Display, Window, C.c_int, C.c_long, C.POINTER(Event)]
    display = x.XOpenDisplay(sys.argv[1].encode())
    if not display:
        raise RuntimeError('Private test display unavailable')
    window = x.XCreateSimpleWindow(display, x.XDefaultRootWindow(display), 0, 0, 1, 1, 0, 0, 0)
    atom = lambda name: x.XInternAtom(display, name.encode(), 0)
    clipboard, utf8, string, targets, atoms = map(atom, ('CLIPBOARD', 'UTF8_STRING', 'STRING', 'TARGETS', 'ATOM'))
    x.XSetSelectionOwner(display, clipboard, window, 0); x.XFlush(display)
    print('READY', flush=True)
    while True:
        event = Event(); x.XNextEvent(display, C.byref(event))
        if event.type != 30:
            continue
        request = event.request
        prop = request.property or request.target
        response = Event()
        response.selection = Selection(31, 0, 1, display, request.requestor, request.selection, request.target, prop, request.time)
        if request.target == targets:
            values = (C.c_ulong * 3)(utf8, string, targets)
            x.XChangeProperty(display, request.requestor, prop, atoms, 32, 0, C.cast(values, C.c_void_p), 3)
        elif request.target in (utf8, string):
            data = C.create_string_buffer(text)
            x.XChangeProperty(display, request.requestor, prop, request.target, 8, 0, C.cast(data, C.c_void_p), len(text))
        else:
            response.selection.property = 0
        x.XSendEvent(display, request.requestor, 0, 0, C.byref(response)); x.XFlush(display)


if __name__ == '__main__':
    main()
