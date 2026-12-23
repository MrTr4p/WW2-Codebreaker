namespace Codebreaker
{
    public static class OraclePython
    {
        public const string Library = @"""""""Chosen-ciphertext CBC attack. The game endpoint returns padding validity only.
No AES key or plaintext is available to this client.
""""""
import json
import sys
from pathlib import Path


def split_blocks(envelope):
    fields = envelope.strip().split(':')
    if len(fields) != 3 or fields[0] != 'CBC1':
        raise ValueError('Select a CBC1 padding-oracle intercept')
    iv, ciphertext = bytes.fromhex(fields[1]), bytes.fromhex(fields[2])
    if len(iv) != 16 or not ciphertext or len(ciphertext) % 16:
        raise ValueError('IV and ciphertext must contain complete 16-byte blocks')
    return [iv] + [ciphertext[i:i+16] for i in range(0, len(ciphertext), 16)]


class OracleClient:
    """"""Exchange bounded batches with the simulated endpoint over the game's stdin/stdout bridge.""""""
    def __init__(self, packet=None, session=None):
        if packet is None:
            packet, session = map(int, Path('captures/selected-oracle.txt').read_text().split())
        self.packet, self.session, self.queries = packet, session, 0

    def query_many(self, target, previous_blocks):
        previous_blocks = list(previous_blocks)
        if not 1 <= len(previous_blocks) <= 256:
            raise ValueError('Use 1-256 probes per batch')
        if len(target) != 16 or any(len(p) != 16 for p in previous_blocks):
            raise ValueError('Every target and forged previous block must have 16 bytes')
        request = ' '.join((str(self.packet), str(self.session), target.hex(),
                            ','.join(bytes(p).hex() for p in previous_blocks)))
        print('__CB_PADDING__ ' + request, flush=True)
        reply = sys.stdin.readline().strip()
        if reply.startswith('ERROR '):
            raise RuntimeError(reply[6:])
        if len(reply) != len(previous_blocks) or set(reply) - {'0', '1'}:
            raise RuntimeError('Padding endpoint disconnected or returned an invalid response')
        self.queries += len(previous_blocks)
        return [bit == '1' for bit in reply]

    def query(self, previous, target):
        return self.query_many(target, [previous])[0]


def make_probe(previous, recovered, position, guess, forge):
    """"""Set the candidate byte and known suffix to the desired PKCS#7 padding.""""""
    padding = 16 - position
    changed = bytearray(previous)
    for j in range(position + 1, 16):
        changed[j] = forge(previous[j], recovered[j], padding)
    changed[position] = forge(previous[position], guess, padding)
    return changed


def recover_block(previous, target, oracle, forge, on_byte=None):
    """"""Recover plaintext right to left, using boolean responses only.""""""
    recovered = bytearray(16)
    for position in range(15, -1, -1):
        probes = [make_probe(previous, recovered, position, guess, forge)
                  for guess in range(256)]
        oracle_results = oracle.query_many(target, probes)
        candidates = [g for g, valid in enumerate(oracle_results) if valid]
        # For padding 01, reject an accidental 02 02 (or longer) ending.
        # Flipping the preceding byte must preserve genuine padding 01.
        if position == 15:
            confirmed = []
            for guess in candidates:
                check = bytearray(probes[guess])
                check[position - 1] ^= 1
                if oracle.query(check, target):
                    confirmed.append(guess)
            candidates = confirmed
        if len(candidates) != 1:
            raise ValueError(f'Byte {position}: {len(candidates)} confirmed candidates. '
                             'Check the XOR formula, recovered suffix, and padding value.')
        recovered[position] = candidates[0]
        print(f'BYTE {position:02d}: {candidates[0]:02x} confirmed | '
              f'{256-len([r for r in oracle_results if r])} invalid guesses', flush=True)
        if on_byte:
            on_byte(position, recovered)
    return bytes(recovered)


def remove_padding(plaintext):
    if not plaintext:
        raise ValueError('No recovered blocks')
    padding = plaintext[-1]
    if not 1 <= padding <= 16 or plaintext[-padding:] != bytes([padding]) * padding:
        raise ValueError('Recovered message has invalid PKCS#7 padding')
    return plaintext[:-padding]


def recover_message(envelope, oracle, forge, block_numbers):
    """"""Run the player's formula on chosen blocks; incomplete attacks never file a reading.""""""
    blocks = split_blocks(envelope)
    chosen = list(block_numbers)
    if not chosen or len(set(chosen)) != len(chosen) or any(not 1 <= b < len(blocks) for b in chosen):
        raise ValueError(f'Choose unique ciphertext block numbers 1 through {len(blocks)-1}')
    progress = {'packet': oracle.packet, 'session': oracle.session, 'blocks': {}, 'queries': 0}
    for number in chosen:
        def on_byte(position, recovered):
            progress['blocks'][str(number)] = '__' * position + recovered[position:].hex()
            progress['queries'] = oracle.queries
            Path('notes/oracle-progress.json').write_text(json.dumps(progress, indent=2))
        recovered = recover_block(blocks[number-1], blocks[number], oracle, forge, on_byte)
        progress['blocks'][str(number)] = recovered.hex()
        progress['queries'] = oracle.queries
        Path('notes/oracle-progress.json').write_text(json.dumps(progress, indent=2))
        printable = ''.join(chr(b) if 32 <= b < 127 else '.' for b in recovered)
        print(f'BLOCK {number}: {recovered.hex()} | {printable} | {oracle.queries} probes', flush=True)
    if set(chosen) != set(range(1, len(blocks))):
        raise ValueError('Partial recovery saved in notes/oracle-progress.json. Choose every block to file the complete order.')
    padded = b''.join(bytes.fromhex(progress['blocks'][str(n)]) for n in range(1, len(blocks)))
    return remove_padding(padded).decode('utf-8')
";
    }
}
