import os
import re
import shutil
import subprocess


SEWT = "C:\\Program Files (x86)\\Steam\\steamapps\\common\\SpaceEngineers\\Bin64\\SEWorkshopTool.exe"
MODS_DIR = "SpaceEngineers\\Mods"

EXCLUDE_FILES = [".bat", ".psd", ".md", ".py", ".gitattributes", ".gitignore", ".sln", ".csproj", ".mod", ".sbmi", ".zip"]
EXCLUDE_DIRS = ["bin", "obj", "WebWiki", ".git"]

UPLOAD_DESC = False
UPLOAD_PN = True

TAGS = ["Other", "ServerScripts", "NPC"]

MOD_NAME_OVERRIDE = "Modular Encounters Systems"

DRY_RUN = False

def inline_md_to_bbcode(text: str) -> str:
    # Inline code `CODE` has no equivalent on Steam, so it is put in quotation marks.
    # It is swapped for placeholders first so that nothing inside it gets formatted.
    codes = re.findall(r'`([^`]+)`', text)
    text = re.sub(r'`[^`]+`', '\0', text)

    # Images with links [![](IMAGE_LINK)](WEB_LINK)
    text = re.sub(r'\[!\[[^\]]*\]\(([^)]+)\)\]\(([^)]+)\)', r'[url=\2][img]\1[/img][/url]', text)

    # Simple Images ![](IMAGE_LINK)
    text = re.sub(r'!\[[^\]]*\]\(([^)]+)\)', r'[img]\1[/img]', text)

    # Simple URLs [LINK_TEXT](WEB_LINK)
    text = re.sub(r'\[([^\]]+)\]\(([^)]+)\)', r'[url=\2]\1[/url]', text)

    # Bold
    text = re.sub(r'\*\*(?!\s)(.+?)(?<!\s)\*\*(?!\*)', r'[b]\1[/b]', text)

    # Cursive
    text = re.sub(r'\*(?!\s)(.+?)(?<!\s)\*', r'[i]\1[/i]', text)

    for code in codes:
        text = text.replace('\0', f'"{code}"', 1)

    return text


def md_to_steam_bbcode(md: str) -> str:
    bbcode = []
    list_indents = []   # Indentation of every list that is currently open, outermost first
    blank_lines = 0     # Held back until it is clear whether a list continues after them
    after_heading = False

    def close_lists(indent: int = -1):
        while list_indents and list_indents[-1] > indent:
            list_indents.pop()
            bbcode.append("[/list]\n")

    lines = md.expandtabs(4).splitlines()
    i = 0
    while i < len(lines):
        line = lines[i].rstrip()
        i += 1

        if line == "":
            # Headings already come with spacing on Steam
            if not after_heading:
                blank_lines += 1
            continue

        after_heading = False
        text = line.lstrip()
        indent = len(line) - len(text)

        # Unordered Lists
        item = re.match(r'[*+-]\s+(.*)', text)
        if item:
            if not list_indents:
                bbcode.append("\n" * blank_lines)
            blank_lines = 0

            close_lists(indent)
            if not list_indents or indent > list_indents[-1]:
                list_indents.append(indent)
                bbcode.append("[list]\n")

            bbcode.append("[*]" + inline_md_to_bbcode(item.group(1)) + "\n")
            continue

        # Indented text below a list item belongs to that item
        if list_indents and indent > list_indents[0]:
            close_lists(indent - 1)
            bbcode.append("\n" * blank_lines + inline_md_to_bbcode(text) + "\n")
            blank_lines = 0
            continue

        close_lists()
        bbcode.append("\n" * blank_lines)
        blank_lines = 0

        # Quote
        if line.startswith(">"):
            quote = [line]
            while i < len(lines) and lines[i].startswith(">"):
                quote.append(lines[i])
                i += 1
            quote_text = "\n".join(re.sub(r'^> ?', '', q) for q in quote)
            bbcode.append("[quote]\n" + md_to_steam_bbcode(quote_text) + "[/quote]\n")
            continue

        # Headings
        heading = re.match(r'(#{1,3})\s+(.*)', line)
        if heading:
            level = len(heading.group(1))
            bbcode.append(f"[h{level}]{inline_md_to_bbcode(heading.group(2))}[/h{level}]\n")
            after_heading = True
            continue

        # Images on consecutive lines are placed next to each other
        new_l = inline_md_to_bbcode(line)
        bbcode.append(new_l if new_l.endswith("[/img]") else new_l + "\n")

    close_lists()

    return "".join(bbcode)


def path_adjustments() -> str:
    new_path = ""
    current_path = os.path.dirname(__file__)

    if current_path.endswith("\\Content"):
        mod_name = current_path.split("\\")[-2]
    elif current_path.endswith("\\modpack"):
        mod_name = current_path.split("\\")[-2]
    else:
        mod_name = current_path.split("\\")[-1]

    if MOD_NAME_OVERRIDE != "":
        new_path = os.path.join(os.getenv('APPDATA'), MODS_DIR, MOD_NAME_OVERRIDE)
    else:
        new_path = os.path.join(os.getenv('APPDATA'), MODS_DIR, mod_name)

    return new_path


def copy_files_recursive(source: str, destination: str):

    for root, dirs, files in os.walk(source):

        root = root[0].capitalize() + root[1:]

        skip = False
        for x_dir in EXCLUDE_DIRS:
            if x_dir in root:
                skip = True
        if skip:
            continue

        dst_root = destination + root[len(source):]

        for item in files:
            src_file = os.path.join(root, item)

            for x_dir in EXCLUDE_DIRS:
                if f"\\{x_dir}\\" in src_file or f"\\{x_dir}" in src_file:
                    skip = True
            if skip:
                continue

            if os.path.splitext(item)[1] in EXCLUDE_FILES:
                continue

            dst_file = os.path.join(dst_root, item)
            if not os.path.exists(os.path.dirname(dst_file)):
                os.makedirs(os.path.dirname(dst_file), exist_ok=True)
            shutil.copy2(src_file, dst_file)


def main():
    mod_dir = path_adjustments()
    os.chdir(mod_dir)

    temp_folder = os.path.join(mod_dir, 'temp')
    copy_files_recursive(mod_dir, temp_folder)

    with open(os.path.join(mod_dir, "Data", "Scripts", "ModularEncountersSystems", "Core", 'MES_SessionCore.cs')) as f:
        lines = f.readlines()

    key = "\t\tpublic static string ModVersion = \""
    version = "UNKNOWN"
    for l in lines:
        if l.startswith(key):
            version = l.split(key)[1].split('"')[0].replace(".","-")

    target = os.path.join(mod_dir, f"modular-encounters-systems_{version}")
    zipfile = shutil.make_archive(target, 'zip', temp_folder)
    shutil.rmtree(temp_folder)

    if DRY_RUN:
        args = [SEWT, "push", "--dry-run", "--compile", "--mods", mod_dir]
    else:
        args = [SEWT, "push", "--compile", "--mods", mod_dir]

    if len(EXCLUDE_FILES) > 0:
        args.append("--exclude-ext")
        for i in EXCLUDE_FILES:
            args.append(i)

    if len(EXCLUDE_DIRS) > 0:
        args.append("--exclude-path")
        for i in EXCLUDE_DIRS:
            args.append(i)

    if UPLOAD_DESC:
        desc_src_path = os.path.join(mod_dir, "description.md")

        if os.path.exists(desc_src_path):
            args.append("--description")
            args.append("description_tmp.md")

            with open(desc_src_path, 'r') as f:
                description_text = f.read()
            f.close()

            desc_path = os.path.join(mod_dir, "description_tmp.md")
            desc_file = open(desc_path, "w")
            desc_file.write(md_to_steam_bbcode(description_text))
            desc_file.close()

    if UPLOAD_PN:
        pn_src_path = os.path.join(mod_dir, "patch_notes.md")

        if os.path.exists(pn_src_path):
            args.append("--message")
            args.append("patch_notes_tmp.md")

            with open(pn_src_path, 'r') as f:
                patch_notes_text = f.read()
            f.close()

            pn_path = os.path.join(mod_dir, "patch_notes_tmp.md")
            pn_file = open(pn_path, "w")
            pn_file.write(md_to_steam_bbcode(patch_notes_text))
            pn_file.close()

    if len(TAGS) > 0:
        args.append("--tags")
        for tag in TAGS:
            args.append(tag)

    subprocess.call(args, cwd=mod_dir, shell=True)

    if UPLOAD_DESC and os.path.exists(desc_path):
        os.remove(desc_path)
    if UPLOAD_PN and os.path.exists(pn_path):
        os.remove(pn_path)

    return


if __name__ == '__main__':
    main()