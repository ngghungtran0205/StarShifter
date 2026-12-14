#!/usr/bin/env python3
"""Minimal CSPRNG random username, password, and birthday generator."""

import argparse
import calendar
from datetime import date, datetime
from pathlib import Path
import secrets
import string
import sys
import time

FIRST_WORDS = (
    "Amber", "Apex", "Arctic", "Ash", "Astral", "Atomic", "Azure", "Blaze",
    "Bold", "Brave", "Bright", "Brisk", "Bronze", "Calm", "Cedar", "Cinder",
    "Clever", "Cobalt", "Copper", "Coral", "Cosmic", "Crimson", "Crisp", "Cyber",
    "Daring", "Dawn", "Deep", "Delta", "Dusk", "Eager", "Electric", "Ember",
    "Fierce", "Fleet", "Flint", "Frost", "Gilded", "Glacial", "Golden", "Granite",
    "Hidden", "Hollow", "Hunter", "Hyper", "Iron", "Ivory", "Jade", "Keen",
    "Kinetic", "Lively", "Lone", "Lucky", "Lunar", "Mighty", "Misty", "Mystic",
    "Neon", "Nimble", "Noble", "Nordic", "Obsidian", "Onyx", "Opal", "Orbit",
    "Phantom", "Pixel", "Polar", "Prime", "Prism", "Quantum", "Quick", "Quiet",
    "Radiant", "Rapid", "Rebel", "Risky", "Rogue", "Royal", "Ruby", "Rustic",
    "Savage", "Scarlet", "Seeker", "Shadow", "Sharp", "Silent", "Silver", "Slick",
    "Solar", "Sonic", "Steady", "Steel", "Storm", "Stray", "Swift", "Titan",
    "Turbo", "Velvet", "Vivid", "Wild",
)

SECOND_WORDS = (
    "Anchor", "Anvil", "Arrow", "Atlas", "Badger", "Beacon", "Bear", "Blade",
    "Bolt", "Bow", "Bridge", "Brook", "Cafe", "Canyon", "Castle", "Cedar",
    "Cipher", "Claw", "Cloud", "Cobra", "Comet", "Compass", "Condor", "Core",
    "Cove", "Crane", "Crest", "Crow", "Crown", "Dagger", "Drift", "Dune",
    "Eagle", "Echo", "Edge", "Falcon", "Fang", "Field", "Finch", "Flame",
    "Flare", "Forge", "Fox", "Gale", "Gate", "Ghost", "Glade", "Grove",
    "Harbor", "Hawk", "Helm", "Heron", "Horizon", "Hound", "Isle", "Jaguar",
    "Jet", "Keep", "Kite", "Knight", "Lance", "Lantern", "Lark", "Leaf",
    "Lynx", "Mantle", "Meadow", "Mesa", "Meteor", "Mint", "Mirage", "Nova",
    "Oak", "Orchard", "Osprey", "Otter", "Owl", "Peak", "Pebble", "Phoenix",
    "Pike", "Pine", "Port", "Pulse", "Quill", "Raven", "Reef", "Ridge",
    "River", "Scout", "Shield", "Spark", "Spear", "Spire", "Summit", "Talon",
    "Tower", "Trail", "Viper", "Wolf",
)

PASSWORD_SYMBOLS = "!@#$&"
DEFAULT_OUTPUT_FILE = "credentials.txt"


def generate_username(digit_count: int = 4) -> str:
    if digit_count < 0 or digit_count > 8:
        raise ValueError("--digits must be between 0 and 8")
    w1 = secrets.choice(FIRST_WORDS)
    w2 = secrets.choice(SECOND_WORDS)
    if digit_count == 0:
        return f"{w1}{w2}"
    suffix = "".join(secrets.choice(string.digits) for _ in range(digit_count))
    return f"{w1}{w2}{suffix}"


def generate_password(length: int = 16, use_symbols: bool = True) -> str:
    pools = [string.ascii_lowercase, string.ascii_uppercase, string.digits]
    if use_symbols:
        pools.append(PASSWORD_SYMBOLS)

    if length < len(pools):
        raise ValueError(f"password length must be at least {len(pools)}")

    chars = [secrets.choice(pool) for pool in pools]
    all_chars = "".join(pools)
    chars.extend(secrets.choice(all_chars) for _ in range(length - len(chars)))

    # Fisher-Yates shuffle using CSPRNG
    for i in range(len(chars) - 1, 0, -1):
        j = secrets.randbelow(i + 1)
        chars[i], chars[j] = chars[j], chars[i]

    return "".join(chars)


def generate_birthday(min_year: int = 1996, max_year: int = 2003) -> date:
    if min_year < 1900 or max_year > 2100 or min_year > max_year:
        raise ValueError("year range must satisfy 1900 <= min-year <= max-year <= 2100")
    year = min_year + secrets.randbelow(max_year - min_year + 1)
    month = 1 + secrets.randbelow(12)
    day = 1 + secrets.randbelow(calendar.monthrange(year, month)[1])
    return date(year, month, day)


def parse_args(argv: list[str] | None = None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Generate random username, password, and birthday entries."
    )
    parser.add_argument(
        "-n",
        "--count",
        type=int,
        default=0,
        help="number of entries to generate; 0 auto-loops until Ctrl+C (default: 0)",
    )
    parser.add_argument(
        "--delay",
        type=float,
        default=1.0,
        help="seconds between generated entries in loop (default: 1.0)",
    )
    parser.add_argument(
        "--digits",
        type=int,
        default=4,
        help="trailing digits on username, 0..8 (default: 4)",
    )
    parser.add_argument(
        "--pass-len", type=int, default=16, help="password length, >= 4 (default: 16)"
    )
    parser.add_argument(
        "--min-year", type=int, default=1996, help="minimum birthday year (default: 1996)"
    )
    parser.add_argument(
        "--max-year", type=int, default=2003, help="maximum birthday year (default: 2003)"
    )
    parser.add_argument(
        "--no-symbols", action="store_true", help="exclude symbols (!@#$&) from passwords"
    )
    parser.add_argument(
        "-o",
        "--out",
        type=str,
        default=None,
        help=f"output file path (default: {DEFAULT_OUTPUT_FILE} next to script)",
    )
    return parser.parse_args(argv)


def resolve_output_path(custom_path: str | None) -> Path:
    if not custom_path:
        return Path(__file__).resolve().parent / DEFAULT_OUTPUT_FILE
    return Path(custom_path).resolve()


def main(argv: list[str] | None = None) -> int:
    args = parse_args(argv)
    if args.count < 0:
        print("error: --count must be 0 (infinite) or >= 1", file=sys.stderr)
        return 2
    if args.delay < 0:
        print("error: --delay must be >= 0", file=sys.stderr)
        return 2
    if args.digits < 0 or args.digits > 8:
        print("error: --digits must be between 0 and 8", file=sys.stderr)
        return 2
    if args.min_year < 1900 or args.max_year > 2100 or args.min_year > args.max_year:
        print("error: year range must satisfy 1900 <= --min-year <= --max-year <= 2100", file=sys.stderr)
        return 2
    min_pass_len = 3 if args.no_symbols else 4
    if args.pass_len < min_pass_len:
        print(f"error: password length must be at least {min_pass_len}", file=sys.stderr)
        return 2

    out_path = resolve_output_path(args.out)
    try:
        out_path.parent.mkdir(parents=True, exist_ok=True)
    except OSError as exc:
        print(f"error: failed creating output directory: {exc}", file=sys.stderr)
        return 1

    generated = 0
    try:
        with out_path.open("a", encoding="utf-8", newline="\n") as fh:
            print(f"Saving to: {out_path}", flush=True)
            while True:
                username = generate_username(args.digits)
                password = generate_password(args.pass_len, use_symbols=not args.no_symbols)
                birthday = generate_birthday(args.min_year, args.max_year)
                created_at = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

                fh.write(f"{created_at} | {username}:{password}:{birthday.isoformat()}\n")
                fh.flush()

                print(flush=True)
                print(f"Created:  {created_at}", flush=True)
                print(f"Username: {username}", flush=True)
                print(f"Password: {password}", flush=True)
                print(f"Birthday: {birthday.strftime('%B %d, %Y')}", flush=True)
                generated += 1

                if args.count > 0 and generated >= args.count:
                    break
                if args.delay > 0:
                    time.sleep(args.delay)
    except OSError as exc:
        print(f"error: failed writing output file: {exc}", file=sys.stderr)
        return 1
    except KeyboardInterrupt:
        return 0

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
