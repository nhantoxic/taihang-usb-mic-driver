#!/usr/bin/env python3
"""Cong cu & LaunchAgent cho module mic USB AISpeech Taihang tren macOS (03FE:0301 -> 5448:1528)."""

import argparse
import ctypes.util
import datetime
import os
import struct
import sys
import time

import usb.backend.libusb1
import usb.core
import usb.util

DFU_VID = 0x03FE
DFU_PID = 0x0301
RT_VID = 0x5448
RT_PID = 0x1528

DEFAULT_FW = os.path.join(os.path.dirname(os.path.abspath(__file__)), "firmware.fw")

DFU_DETACH = 0
DFU_DNLOAD = 1
DFU_GETSTATUS = 3
DFU_CLRSTATUS = 4

DFU_STATES = {
    0: "appIDLE",
    1: "appDETACH",
    2: "dfuIDLE",
    3: "dfuDNLOAD-SYNC",
    4: "dfuDNBUSY",
    5: "dfuDNLOAD-IDLE",
    6: "dfuMANIFEST-SYNC",
    7: "dfuMANIFEST",
    8: "dfuMANIFEST-WAIT-RESET",
    9: "dfuUPLOAD-IDLE",
    10: "dfuERROR",
}


def _build_crc16_table():
    table = []
    for i in range(256):
        c = i
        for _ in range(8):
            if c & 1:
                c = (c >> 1) ^ 0x8408
            else:
                c >>= 1
        table.append(c & 0xFFFF)
    return tuple(table)


CRC16_TABLE = _build_crc16_table()


def crc16(buf, init=0):
    crc = init & 0xFFFF
    for b in buf:
        crc = ((crc >> 8) ^ CRC16_TABLE[(crc ^ b) & 0xFF]) & 0xFFFF
    return crc


def find_libusb_path():
    """Tim duong dan thu vien libusb-1.0 (macOS Apple Silicon, Intel, hoac Windows test)."""
    candidates = [
        "/opt/homebrew/lib/libusb-1.0.dylib",
        "/usr/local/lib/libusb-1.0.dylib",
        "/opt/local/lib/libusb-1.0.dylib",
    ]
    for p in candidates:
        if os.path.isfile(p):
            return p
    found = ctypes.util.find_library("usb-1.0")
    if found:
        return found
    if sys.platform == "win32":
        win_dll = r"D:\mr_universal_tool\mr527\libusb-1.0.dll"
        if os.path.isfile(win_dll):
            return win_dll
    return None


def get_backend():
    lib_path = find_libusb_path()
    backend = usb.backend.libusb1.get_backend(
        find_library=(lambda _n: lib_path) if lib_path else None
    )
    if backend is None:
        raise RuntimeError(
            "Khong nap duoc libusb-1.0. Tren macOS hay chay: brew install libusb"
        )
    return backend


class Logger:
    def __init__(self, log_path=None):
        self.log_path = log_path

    def log(self, msg):
        ts = datetime.datetime.now().strftime("%Y-%m-%d %H:%M:%S")
        line = f"[{ts}] {msg}"
        print(line, flush=True)
        if not self.log_path:
            return
        try:
            parent = os.path.dirname(os.path.abspath(self.log_path))
            os.makedirs(parent, exist_ok=True)
            if os.path.isfile(self.log_path) and os.path.getsize(self.log_path) > 262144:
                bak = self.log_path + ".bak"
                if os.path.isfile(bak):
                    os.remove(bak)
                os.replace(self.log_path, bak)
            with open(self.log_path, "a", encoding="utf-8") as fp:
                fp.write(line + "\n")
        except OSError:
            pass


def parse_dfu_func_desc(raw_bytes):
    idx = 0
    while idx + 2 <= len(raw_bytes):
        length = raw_bytes[idx]
        if length < 2 or idx + length > len(raw_bytes):
            break
        dtype = raw_bytes[idx + 1]
        if dtype == 0x21 and length >= 9:
            bm_attr = raw_bytes[idx + 2]
            w_detach_to, w_xfer_sz, bcd_dfu = struct.unpack_from("<HHH", raw_bytes, idx + 3)
            return {
                "bmAttributes": bm_attr,
                "wDetachTimeOut": w_detach_to,
                "wTransferSize": w_xfer_sz,
                "bcdDFUVersion": bcd_dfu,
            }
        idx += length
    return None


def find_dfu_interfaces(dev):
    entries = []
    dfu_func = None
    for cfg in dev:
        for intf in cfg:
            extra = bytes(getattr(intf, "extra_descriptors", b"") or b"")
            func = parse_dfu_func_desc(extra)
            if func and dfu_func is None:
                dfu_func = func
            entries.append((cfg, intf, func))
    return entries, dfu_func


def dfu_get_status(dev, intf_num):
    data = bytes(dev.ctrl_transfer(0xA1, DFU_GETSTATUS, 0, intf_num, 6, timeout=5000))
    if len(data) < 6:
        raise RuntimeError(f"DFU_GETSTATUS tra ve thieu byte: {data.hex()}")
    b_status = data[0]
    bw_poll_timeout = data[1] | (data[2] << 8) | (data[3] << 16)
    b_state = data[4]
    i_string = data[5]
    return b_status, bw_poll_timeout, b_state, i_string


def dfu_clear_status(dev, intf_num):
    dev.ctrl_transfer(0x21, DFU_CLRSTATUS, 0, intf_num, None, timeout=5000)


def dfu_dnload(dev, intf_num, block_num, payload):
    return dev.ctrl_transfer(0x21, DFU_DNLOAD, block_num, intf_num, payload, timeout=5000)


def dfu_detach(dev, intf_num, timeout_ms=1000):
    dev.ctrl_transfer(0x21, DFU_DETACH, timeout_ms, intf_num, None, timeout=5000)


def wait_dfu_state(dev, intf_num, target_states, max_polls=200):
    for _ in range(max_polls):
        b_status, poll_ms, b_state, _ = dfu_get_status(dev, intf_num)
        if b_status != 0:
            raise RuntimeError(
                f"Loi DFU status: bStatus={b_status}, "
                f"bState={b_state} ({DFU_STATES.get(b_state, 'UNKNOWN')})"
            )
        if b_state in target_states:
            return b_status, poll_ms, b_state
        time.sleep(poll_ms / 1000.0 if poll_ms > 0 else 0.001)
    raise TimeoutError("Het thoi gian cho trang thai DFU.")


def _send_firmware_blocks(dev, intf_num, fw_data, xfer_size, log_fn):
    total = len(fw_data)
    block_num = 0
    offset = 0
    next_pct = 25

    while offset < total:
        chunk = fw_data[offset : offset + xfer_size]
        sent = dfu_dnload(dev, intf_num, block_num, chunk)
        if sent != len(chunk):
            raise RuntimeError(f"Block {block_num}: gui thieu {sent}/{len(chunk)} bytes")
        wait_dfu_state(dev, intf_num, {5})
        offset += len(chunk)
        block_num += 1
        pct = offset * 100.0 / total
        if pct >= next_pct or offset == total:
            log_fn(f"  DFU upload: {offset}/{total} bytes ({pct:.1f}%)")
            while next_pct <= pct:
                next_pct += 25
    return block_num


def boot_firmware(fw_path, xfer_size_override=4096, log_fn=print):
    if not os.path.isfile(fw_path):
        raise FileNotFoundError(f"Khong tim thay file firmware: {fw_path}")

    with open(fw_path, "rb") as fp:
        fw_data = fp.read()

    backend = get_backend()
    dev = usb.core.find(idVendor=DFU_VID, idProduct=DFU_PID, backend=backend)
    if dev is None:
        raise RuntimeError(f"Khong tim thay thiet bi DFU {DFU_VID:04X}:{DFU_PID:04X}.")

    entries, dfu_func = find_dfu_interfaces(dev)
    if dfu_func is None:
        try:
            import usb.control
            raw_cfg = bytes(usb.control.get_descriptor(dev, 64, usb.util.DESC_TYPE_CONFIG, 0))
            dfu_func = parse_dfu_func_desc(raw_cfg)
        except usb.core.USBError:
            dfu_func = None

    if dfu_func is None:
        xfer_size = xfer_size_override or 4096
    else:
        xfer_size = xfer_size_override or dfu_func["wTransferSize"] or 4096

    dfu_intf_num = 0
    for _cfg, intf, _f in entries:
        if intf.bInterfaceClass == 0xFE and intf.bInterfaceSubClass == 0x01:
            dfu_intf_num = intf.bInterfaceNumber
            break

    log_fn(f"Bat dau nap {len(fw_data)}B len {DFU_VID:04X}:{DFU_PID:04X} (intf={dfu_intf_num}, xfer={xfer_size})...")
    try:
        dev.set_configuration()
    except usb.core.USBError:
        pass
    usb.util.claim_interface(dev, dfu_intf_num)
    try:
        dev.set_interface_altsetting(interface=dfu_intf_num, alternate_setting=0)
    except usb.core.USBError:
        pass

    st, _poll_ms, state, _ = dfu_get_status(dev, dfu_intf_num)
    if state == 10:
        log_fn(f"Trang thai ban dau DFU loi (bStatus={st}, state=10) -> dang xoa loi...")
        dfu_clear_status(dev, dfu_intf_num)

    t0 = time.perf_counter()
    try:
        block_num = _send_firmware_blocks(dev, dfu_intf_num, fw_data, xfer_size, log_fn)
    except (usb.core.USBError, RuntimeError) as exc:
        if xfer_size > 1024:
            log_fn(f"[CANH BAO] xfer={xfer_size} loi ({exc}) -> thu lai voi xfer=1024...")
            try:
                _st, _pm, cur_state, _ = dfu_get_status(dev, dfu_intf_num)
                if cur_state == 10:
                    dfu_clear_status(dev, dfu_intf_num)
            except usb.core.USBError:
                pass
            xfer_size = 1024
            t0 = time.perf_counter()
            block_num = _send_firmware_blocks(dev, dfu_intf_num, fw_data, xfer_size, log_fn)
        else:
            raise

    elapsed = time.perf_counter() - t0
    log_fn(f"Da truyen xong firmware trong {elapsed:.2f}s (xfer={xfer_size}). Dang manifest...")
    disconnected = False
    try:
        dfu_dnload(dev, dfu_intf_num, block_num, b"")
        wait_dfu_state(dev, dfu_intf_num, {2, 8})
    except usb.core.USBError:
        disconnected = True

    if not disconnected:
        try:
            dfu_detach(dev, dfu_intf_num, 1000)
        except usb.core.USBError:
            pass
        try:
            dev.reset()
        except usb.core.USBError:
            pass

    try:
        usb.util.release_interface(dev, dfu_intf_num)
        usb.util.dispose_resources(dev)
    except usb.core.USBError:
        pass
    log_fn("Hoan tat DFU boot.")


def _vdcmd_header(cmd_type, cmd_id, addr, length):
    return b"\x96\xB4\x5A\x78" + bytes(
        [
            cmd_type & 0xFF,
            cmd_id & 0xFF,
            (addr >> 24) & 0xFF,
            addr & 0xFF,
            (addr >> 8) & 0xFF,
            (addr >> 16) & 0xFF,
            length & 0xFF,
            (length >> 8) & 0xFF,
        ]
    )


def vdcmd_read(dev, cmd_type, cmd_id, addr, length, windex=2):
    hdr = _vdcmd_header(cmd_type, cmd_id, addr, length)
    pkt = hdr + struct.pack("<H", crc16(hdr))
    sent = dev.ctrl_transfer(0x41, 0x45, 0, windex, pkt, timeout=5000)
    if sent != len(pkt):
        raise RuntimeError(f"vdcmd_read OUT gui thieu ({sent}/{len(pkt)})")
    resp = bytes(dev.ctrl_transfer(0xC1, 0x44, 0, windex, length + 14, timeout=5000))
    if len(resp) < 14:
        return False, b""
    got_crc = struct.unpack_from("<H", resp, len(resp) - 2)[0]
    exp_crc = crc16(resp[:-2])
    payload = resp[12:-2] if len(resp) > 14 else b""
    return (got_crc == exp_crc), payload


def vdcmd_write(dev, cmd_type, cmd_id, addr=0, length=0, payload=b"", windex=2):
    hdr = _vdcmd_header(cmd_type, cmd_id, addr, length)
    body = hdr + payload
    pkt = body + struct.pack("<H", crc16(body))
    sent = dev.ctrl_transfer(0x41, 0x45, 0, windex, pkt, timeout=5000)
    if sent != len(pkt):
        raise RuntimeError(f"vdcmd_write gui thieu ({sent}/{len(pkt)})")
    return sent


def open_runtime_ctrl():
    """Mo interface 2 (MI_02) cua 5448:1528 ma KHONG goi set_configuration() de giu AppleUSBAudio."""
    backend = get_backend()
    dev = usb.core.find(idVendor=RT_VID, idProduct=RT_PID, backend=backend)
    if dev is None:
        return None, None
    for intf in (2, 0):
        try:
            usb.util.claim_interface(dev, intf)
            return dev, intf
        except (usb.core.USBError, NotImplementedError):
            pass
    try:
        usb.util.dispose_resources(dev)
    except usb.core.USBError:
        pass
    raise RuntimeError(
        "Thay 5448:1528 nhung khong claim duoc interface 2 (vdcmd). "
        "Kiem tra quyen USB hoac thu rut cam lai."
    )


def close_runtime_ctrl(dev, intf):
    if dev is None:
        return
    try:
        if intf is not None:
            usb.util.release_interface(dev, intf)
    except usb.core.USBError:
        pass
    try:
        usb.util.dispose_resources(dev)
    except usb.core.USBError:
        pass


def get_work_mode(dev, intf):
    ok, payload = vdcmd_read(dev, 0x02, 0x93, 0, 32, windex=intf)
    txt = payload.split(b"\x00", 1)[0].decode("latin1", errors="replace")
    return ok, txt


def set_work_mode(dev, intf, mode_int):
    s = f'{{"mode":{mode_int}}}'.encode("ascii")
    csum = sum(s) & 0xFF
    payload = s + b"\x00" + bytes([csum])
    vdcmd_write(dev, 0x02, 0xD3, addr=0, length=len(payload), payload=payload, windex=intf)


def get_mic_mode(dev, intf):
    ok, payload = vdcmd_read(dev, 0x02, 0x98, 0, 1, windex=intf)
    return ok, (payload[0] if payload else None)


def apply_runtime_work_mode(work_mode, timeout_s=12.0, log_fn=print):
    if work_mode is None or work_mode < 0:
        return True

    backend = get_backend()
    deadline = time.time() + timeout_s
    log_fn(f"Dang cho {RT_VID:04X}:{RT_PID:04X} xuat hien de dat workMode={work_mode}...")
    found = False
    while time.time() < deadline:
        dev = usb.core.find(idVendor=RT_VID, idProduct=RT_PID, backend=backend)
        if dev is not None:
            try:
                usb.util.dispose_resources(dev)
            except usb.core.USBError:
                pass
            found = True
            break
        time.sleep(0.5)

    if not found:
        log_fn(f"[CANH BAO] Het {timeout_s:.0f}s van chua thay {RT_VID:04X}:{RT_PID:04X}.")
        return False

    time.sleep(1.0)
    dev, intf = open_runtime_ctrl()
    if dev is None:
        return False
    try:
        set_work_mode(dev, intf, work_mode)
        time.sleep(0.25)
        wm_ok, wm_val = get_work_mode(dev, intf)
        mm_ok, mm_val = get_mic_mode(dev, intf)
        log_fn(
            f"Da ap workMode={work_mode} (intf={intf}): "
            f"readback='{wm_val}' (crc_ok={wm_ok}), mic_mode={mm_val} (crc_ok={mm_ok})"
        )
        return wm_ok
    finally:
        close_runtime_ctrl(dev, intf)


def show_status():
    backend = get_backend()
    dfu_dev = usb.core.find(idVendor=DFU_VID, idProduct=DFU_PID, backend=backend)
    dfu_present = dfu_dev is not None
    if dfu_dev is not None:
        usb.util.dispose_resources(dfu_dev)

    rt_dev = usb.core.find(idVendor=RT_VID, idProduct=RT_PID, backend=backend)
    rt_present = rt_dev is not None
    if rt_dev is not None:
        usb.util.dispose_resources(rt_dev)

    print("=== TAIHANG USB MIC STATUS (macOS/libusb) ===")
    print(f"  libusb      : {find_libusb_path() or '<auto>'}")
    print(f"  DFU  (03FE:0301): present={dfu_present}")
    print(f"  Audio(5448:1528): present={rt_present}")

    if rt_present:
        dev, intf = open_runtime_ctrl()
        try:
            wm_ok, wm_val = get_work_mode(dev, intf)
            mm_ok, mm_val = get_mic_mode(dev, intf)
            print(f"  CTRL intf   : {intf}")
            print(f"  workMode    : crc_ok={wm_ok}, val='{wm_val}'")
            print(f"  mic_mode    : crc_ok={mm_ok}, val={mm_val}")
        finally:
            close_runtime_ctrl(dev, intf)


def ensure_runtime_mode_on_start(work_mode, log_fn):
    try:
        backend = get_backend()
        dfu_dev = usb.core.find(idVendor=DFU_VID, idProduct=DFU_PID, backend=backend)
        if dfu_dev is not None:
            usb.util.dispose_resources(dfu_dev)
            return
        dev, intf = open_runtime_ctrl()
        if dev is None:
            return
        try:
            wm_ok, wm_val = get_work_mode(dev, intf)
            if wm_ok and '"mode":0' in wm_val and work_mode >= 0:
                set_work_mode(dev, intf, work_mode)
                time.sleep(0.2)
                wm_ok2, wm_val2 = get_work_mode(dev, intf)
                log_fn(f"Startup thay dang o mode 0 -> da chuyen sang '{wm_val2}' (crc_ok={wm_ok2})")
        finally:
            close_runtime_ctrl(dev, intf)
    except Exception as exc:
        log_fn(f"Startup check note: {exc}")


def watch_loop(fw_path, work_mode, log_fn):
    backend = get_backend()
    log_fn(f"Dang theo doi thiet bi {DFU_VID:04X}:{DFU_PID:04X} (workMode={work_mode}, fw={fw_path})...")
    ensure_runtime_mode_on_start(work_mode, log_fn)

    try:
        while True:
            try:
                dev = usb.core.find(idVendor=DFU_VID, idProduct=DFU_PID, backend=backend)
                if dev is not None:
                    usb.util.dispose_resources(dev)
                    log_fn("Phat hien 03FE:0301 -> dang nap DFU len RAM...")
                    boot_firmware(fw_path, xfer_size_override=4096, log_fn=log_fn)
                    apply_runtime_work_mode(work_mode, timeout_s=12.0, log_fn=log_fn)
                    time.sleep(2.5)
            except KeyboardInterrupt:
                raise
            except Exception as exc:
                log_fn(f"[WATCH ERROR] {exc}")
                time.sleep(2.0)
            time.sleep(1.5)
    except KeyboardInterrupt:
        log_fn("Da dung theo doi.")


def main():
    parser = argparse.ArgumentParser(description="Taihang USB Mic tool cho macOS (03FE:0301 -> 5448:1528)")
    parser.add_argument("--fw", default=DEFAULT_FW, help="Duong dan file firmware .fw")
    parser.add_argument("--work-mode", type=int, default=1, help="workMode ap sau boot (mac dinh: 1, -1 de bo qua)")
    parser.add_argument("--log", default=None, help="Ghi log ra file (danh cho LaunchAgent)")
    group = parser.add_mutually_exclusive_group(required=True)
    group.add_argument("--status", action="store_true", help="Kiem tra trang thai USB, workMode, mic_mode")
    group.add_argument("--boot", action="store_true", help="Nap firmware DFU va dat workMode")
    group.add_argument("--set-mode", type=int, metavar="MODE", help="Dat workMode (0, 1, 2...) cho 5448:1528")
    group.add_argument("--watch", action="store_true", help="Theo doi lien tuc 03FE:0301 va tu nap khi cam USB")
    args = parser.parse_args()

    logger = Logger(args.log)
    try:
        if args.status:
            show_status()
        elif args.boot:
            boot_firmware(args.fw, xfer_size_override=4096, log_fn=logger.log)
            apply_runtime_work_mode(args.work_mode, timeout_s=12.0, log_fn=logger.log)
        elif args.set_mode is not None:
            dev, intf = open_runtime_ctrl()
            if dev is None:
                print(f"Khong tim thay thiet bi {RT_VID:04X}:{RT_PID:04X}.", file=sys.stderr)
                sys.exit(1)
            try:
                set_work_mode(dev, intf, args.set_mode)
                time.sleep(0.25)
                wm_ok, wm_val = get_work_mode(dev, intf)
                mm_ok, mm_val = get_mic_mode(dev, intf)
                print(f"workMode (02 93): crc_ok={wm_ok}, val='{wm_val}'")
                print(f"mic_mode (02 98): crc_ok={mm_ok}, val={mm_val}")
            finally:
                close_runtime_ctrl(dev, intf)
        else:
            watch_loop(args.fw, args.work_mode, logger.log)
    except Exception as exc:
        logger.log(f"[ERROR] {exc}")
        sys.exit(1)


if __name__ == "__main__":
    main()
