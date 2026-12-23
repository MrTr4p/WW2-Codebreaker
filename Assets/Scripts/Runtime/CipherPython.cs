namespace Codebreaker
{
    public static class CipherPython
    {
        public const string AesTemplate = @"from pathlib import Path
from padding_oracle import OracleClient, split_blocks, recover_message

# Complete the XOR rule using your byte experiments at the bench.
def forge(original, guess, padding):
    return original ^ guess  # TODO: include the desired padding

message = Path('captures/selected.txt').read_text().strip()
blocks = split_blocks(message)
BLOCKS = []  # Choose ciphertext blocks 1 through len(blocks)-1
oracle = OracleClient()
reading = recover_message(message, oracle, forge, BLOCKS)
print(reading)
Path('notes/decrypted.txt').write_text(reading + '\n')
# Read scripts/padding_oracle.py to inspect the attack, including false-positive checks.
";
        public const string Template = @"from pathlib import Path
from cipher_tools import decrypt

METHOD = 'caesar'
KEY = None  # Your shift number or keyword
A, B = 5, 0  # Affine multiplier and offset
RAILS = 3
ORDER = [3, 1, 4, 2]
MAP = ''  # Cipher A-Z -> your plaintext replacements
INPUT = 'captures/selected.txt'
OUTPUT = 'notes/decrypted.txt'
REFERENCE = 'captures/selected-reference.txt'
KNOWN = 'captures/selected-known.txt'

text = Path(INPUT).read_text().strip()
reference = Path(REFERENCE).read_text() if METHOD == 'xor' else ''
known = Path(KNOWN).read_text() if METHOD == 'xor' else ''
reading = decrypt(METHOD, text, KEY, A, B, RAILS, ORDER, MAP, reference, known)
print(reading)
Path(OUTPUT).write_text(reading + '\n')
";
        public const string Library = @"""""""Player-readable instruments. Every key comes from your trial settings.""""""
import string

ALPHABET = string.ascii_uppercase

def compact(text):
    return ''.join(c for c in text.upper() if c in ALPHABET + string.digits)

def translate(text, mapping):
    return ''.join(mapping[ord(c)-65] if c in ALPHABET else c for c in text.upper())

def decrypt(method, text, key=None, a=5, b=0, rails=3, order=(3,1,4,2), mapping='', reference='', known=''):
    method = method.lower()
    if method == 'aes':
        from aes_core import decrypt_message
        return decrypt_message(text, str(key or ''))
    if method == 'caesar':
        shift = int(key)
        return translate(text, ''.join(ALPHABET[(i-shift)%26] for i in range(26)))
    if method == 'atbash':
        return translate(text, ALPHABET[::-1])
    if method == 'affine':
        inverse = pow(a, -1, 26)
        return translate(text, ''.join(ALPHABET[(inverse*(i-b))%26] for i in range(26)))
    if method == 'substitution':
        mapping = mapping.upper()
        if len(mapping) != 26 or any(c not in ALPHABET for c in mapping) or len(set(mapping)) != 26:
            raise ValueError('MAP must be the 26 cipher-to-plain replacements, each letter once')
        return translate(text, mapping)
    if method == 'vigenere':
        key = str(key or '').upper()
        if not key or any(c not in ALPHABET for c in key):
            raise ValueError('Enter your keyword')
        result, position = [], 0
        for c in text.upper():
            if c in ALPHABET:
                result.append(ALPHABET[(ord(c)-ord(key[position%len(key)]))%26])
                position += 1
            else:
                result.append(c)
        return ''.join(result)
    if method in ('columns', 'railfence'):
        symbols = compact(text)
        if method == 'columns':
            width = len(order)
            if width < 2 or sorted(order) != list(range(1,width+1)):
                raise ValueError('Use every column number exactly once')
            positions = [i for column in order for i in range(column-1,len(symbols),width)]
        else:
            if not 2 <= rails <= 12:
                raise ValueError('Use 2-12 rails')
            cycle = 2*(rails-1)
            path = [min(i%cycle,cycle-i%cycle) for i in range(len(symbols))]
            positions = [i for rail in range(rails) for i,r in enumerate(path) if r == rail]
        result = ['']*len(symbols)
        for c,i in zip(symbols,positions):
            result[i] = c
        return ''.join(result)
    if method == 'playfair':
        key = str(key or '').upper()
        if not key or any(c not in ALPHABET for c in key):
            raise ValueError('Enter an A-Z keyword')
        square = ''.join(dict.fromkeys((key+ALPHABET).replace('J','I')))
        text = ''.join(text.split()).upper().replace('J','I')
        if len(text)%2 or any(c not in square for c in text):
            raise ValueError('Playfair requires complete letter pairs')
        result = []
        for i in range(0,len(text),2):
            ar,ac = divmod(square.index(text[i]),5)
            br,bc = divmod(square.index(text[i+1]),5)
            if ar == br:
                ac,bc = (ac-1)%5,(bc-1)%5
            elif ac == bc:
                ar,br = (ar-1)%5,(br-1)%5
            else:
                ac,bc = bc,ac
            result.extend((square[ar*5+ac],square[br*5+bc]))
        return ''.join(result)  # Keep X/Q fillers. Times are spelled digit by digit.
    if method == 'xor':
        reference = bytes.fromhex(reference)
        known = compact(known).encode('ascii')
        target = bytes.fromhex(text)
        if not reference or len(reference) != len(known) or len(target) > len(known):
            raise ValueError('Known calibration must cover all reference and target bytes')
        pad = bytes(c^p for c,p in zip(reference,known))
        result = bytes(c^k for c,k in zip(target,pad)).decode('ascii')
        if any(c not in ALPHABET+string.digits for c in result):
            raise ValueError('Wrong reference or pad alignment')
        return result
    raise ValueError('Unknown method: '+method)
";
    }
}
