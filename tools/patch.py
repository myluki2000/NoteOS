import pefile
import struct
import sys

# Marker values (little-endian 8-byte sequences)
DATA_START_MARKER = struct.pack("<Q", 0xB1B2B3B4B5B6B7B8)
DATA_END_MARKER   = struct.pack("<Q", 0xA1A2A3A4A5A6A7A8)

def patch_pe_data_markers(pe_path, output_path):
    with open(pe_path, "rb") as f:
        binary = bytearray(f.read())

    pe = pefile.PE(data=binary, fast_load=True)
    pe.parse_data_directories()

    # Locate the .data section
    data_section = next((s for s in pe.sections if s.Name.startswith(b'.data')), None)
    if not data_section:
        raise RuntimeError(".data section not found.")

    data_va_start = pe.OPTIONAL_HEADER.ImageBase + data_section.VirtualAddress
    data_va_end = data_va_start + data_section.Misc_VirtualSize

    print(f".data section virtual address: start=0x{data_va_start:X}, end=0x{data_va_end:X}")

    # Locate the .my-sec section
    custom_section = next((s for s in pe.sections if s.Name.startswith(b'.my-sec')), None)
    if not custom_section:
        raise RuntimeError(".my-sec section not found.")

    custom_offset = custom_section.PointerToRawData
    custom_size = custom_section.SizeOfRawData

    print(f".my-sec section file offset: {custom_offset}, size: {custom_size}")

    found_start = found_end = False

    for i in range(custom_offset, custom_offset + custom_size - 8 + 1, 8):
        chunk = binary[i:i+8]
        if chunk == DATA_START_MARKER:
            binary[i:i+8] = struct.pack("<Q", data_va_start)
            print(f"Patched data_start at file offset {i}")
            found_start = True
        elif chunk == DATA_END_MARKER:
            binary[i:i+8] = struct.pack("<Q", data_va_end)
            print(f"Patched data_end at file offset {i}")
            found_end = True

    if not (found_start and found_end):
        raise RuntimeError("Could not find both marker values in .my-sec")

    with open(output_path, "wb") as f:
        f.write(binary)

    print(f"Patched PE file written to: {output_path}")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        print("Usage: python patch_pe_data_markers.py <input.efi> <output.efi>")
        sys.exit(1)

    patch_pe_data_markers(sys.argv[1], sys.argv[2])