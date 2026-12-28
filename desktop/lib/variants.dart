part of 'main.dart';

class VariantsDialog extends StatefulWidget {
  const VariantsDialog({super.key, required this.api, required this.product});
  final SkiHubApi api;
  final Map<String, dynamic> product;
  @override
  State<VariantsDialog> createState() => _VariantsDialogState();
}

class _VariantsDialogState extends State<VariantsDialog> {
  final _search = TextEditingController();
  List<Map<String, dynamic>> _items = [];
  int _page = 1, _total = 0;
  bool _loading = true;
  String? _error;
  bool get _isSki => widget.product['categoryId'] == 1;
  String get _path => '/api/catalog/products/${widget.product['id']}/variants';

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void dispose() {
    _search.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final uri = Uri(
        path: _path,
        queryParameters: {
          'page': '$_page',
          'pageSize': '20',
          if (_search.text.trim().isNotEmpty) 'search': _search.text.trim(),
        },
      );
      final result = await widget.api._request('GET', uri.toString());
      if (!mounted) return;
      setState(() {
        _items = (result['items'] as List).cast<Map<String, dynamic>>();
        _total = result['totalCount'] as int;
      });
    } on ApiException catch (e) {
      if (mounted) {
        setState(
          () => _error = e.statusCode == 401
              ? 'Sesija je istekla. Zatvorite prozor i prijavite se ponovo.'
              : e.message,
        );
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _edit([Map<String, dynamic>? variant]) async {
    try {
      const sizes = <Map<String, dynamic>>[];
      final changed = await showDialog<bool>(
        context: context,
        builder: (_) => VariantEditDialog(
          api: widget.api,
          path: _path,
          sizes: sizes,
          variant: variant,
          isSki: _isSki,
        ),
      );
      if (changed == true && mounted) {
        _page = 1;
        await _load();
      }
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    }
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: Row(
      children: [
        Expanded(child: Text('Varijante: ${widget.product['name']}')),
        IconButton(
          tooltip: 'Zatvori',
          onPressed: () => Navigator.pop(context),
          icon: const Icon(Icons.close),
        ),
      ],
    ),
    content: SizedBox(
      width: 760,
      height: 480,
      child: Column(
        children: [
          Row(
            children: [
              Expanded(
                child: TextField(
                  controller: _search,
                  onSubmitted: (_) {
                    _page = 1;
                    _load();
                  },
                  decoration: const InputDecoration(
                    labelText: 'Pretraga po SKU-u ili veličini',
                    prefixIcon: Icon(Icons.search),
                  ),
                ),
              ),
              const SizedBox(width: 12),
              FilledButton.tonal(
                onPressed: _loading
                    ? null
                    : () {
                        _page = 1;
                        _load();
                      },
                child: const Text('Pretraži'),
              ),
              const SizedBox(width: 12),
              FilledButton.icon(
                onPressed: _loading ? null : () => _edit(),
                icon: const Icon(Icons.add),
                label: const Text('Dodaj'),
              ),
            ],
          ),
          const SizedBox(height: 16),
          if (_error != null)
            Text(
              _error!,
              style: TextStyle(color: Theme.of(context).colorScheme.error),
            ),
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : _items.isEmpty
                ? const Center(child: Text('Nema varijanti.'))
                : ListView.separated(
                    itemCount: _items.length,
                    separatorBuilder: (_, _) => const Divider(height: 1),
                    itemBuilder: (context, index) {
                      final item = _items[index];
                      final price = (item['salePrice'] as num).toStringAsFixed(
                        2,
                      );
                      return ListTile(
                        title: Text(
                          '${item['sku']} · ${item['lengthCm'] != null ? '${item['lengthCm']} cm' : item['size'] ?? (_isSki ? 'Dužina nije unesena' : 'Veličina nije određena')}',
                        ),
                        subtitle: Text(
                          'Cijena: $price EUR   ·   Prodajna zaliha: ${item['saleStock']}',
                        ),
                        trailing: IconButton(
                          tooltip: 'Uredi varijantu',
                          onPressed: () => _edit(item),
                          icon: const Icon(Icons.edit_outlined),
                        ),
                      );
                    },
                  ),
          ),
          Row(
            mainAxisAlignment: MainAxisAlignment.end,
            children: [
              Text('Ukupno: $_total'),
              IconButton(
                tooltip: 'Prethodna stranica',
                onPressed: !_loading && _page > 1
                    ? () {
                        _page--;
                        _load();
                      }
                    : null,
                icon: const Icon(Icons.chevron_left),
              ),
              Text('$_page'),
              IconButton(
                tooltip: 'Sljedeća stranica',
                onPressed: !_loading && _page * 20 < _total
                    ? () {
                        _page++;
                        _load();
                      }
                    : null,
                icon: const Icon(Icons.chevron_right),
              ),
            ],
          ),
        ],
      ),
    ),
  );
}

class VariantEditDialog extends StatefulWidget {
  const VariantEditDialog({
    super.key,
    required this.api,
    required this.path,
    required this.sizes,
    required this.variant,
    required this.isSki,
  });
  final SkiHubApi api;
  final String path;
  final List<Map<String, dynamic>> sizes;
  final Map<String, dynamic>? variant;
  final bool isSki;
  @override
  State<VariantEditDialog> createState() => _VariantEditDialogState();
}

class _VariantEditDialogState extends State<VariantEditDialog> {
  final _form = GlobalKey<FormState>();
  late final TextEditingController _sku, _price, _rentalRate, _stock, _lengthCm;
  late final TextEditingController _sizeLabel;
  bool _saving = false;
  String? _error;
  @override
  void initState() {
    super.initState();
    _sku = TextEditingController(text: widget.variant?['sku'] as String? ?? '');
    _price = TextEditingController(
      text: widget.variant == null
          ? ''
          : (widget.variant!['salePrice'] as num).toStringAsFixed(2),
    );
    _rentalRate = TextEditingController(
      text: widget.variant == null
          ? '0'
          : (widget.variant!['rentalDailyRate'] as num).toStringAsFixed(2),
    );
    _stock = TextEditingController(
      text: widget.variant == null
          ? ''
          : widget.variant!['saleStock'].toString(),
    );
    _lengthCm = TextEditingController(
      text: widget.variant?['lengthCm']?.toString() ?? '',
    );
    _sizeLabel = TextEditingController(text: widget.variant?['sizeLabel'] as String? ?? widget.variant?['size'] as String? ?? '');
  }

  @override
  void dispose() {
    _sku.dispose();
    _price.dispose();
    _rentalRate.dispose();
    _stock.dispose();
    _lengthCm.dispose();
    _sizeLabel.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    setState(() {
      _saving = true;
      _error = null;
    });
    try {
      final isEditing = widget.variant != null;
      await widget.api._request(
        isEditing ? 'PUT' : 'POST',
        '${widget.path}${isEditing ? '/${widget.variant!['id']}' : ''}',
        body: {
          'sku': _sku.text.trim(),
          'sizeId': null,
          'sizeLabel': widget.isSki ? null : _sizeLabel.text.trim(),
          'lengthCm': widget.isSki ? int.parse(_lengthCm.text.trim()) : null,
          'salePrice': double.parse(_price.text.trim().replaceAll(',', '.')),
          'rentalDailyRate': double.parse(
            _rentalRate.text.trim().replaceAll(',', '.'),
          ),
          'saleStock': int.parse(_stock.text.trim()),
        },
      );
      if (mounted) {
        ScaffoldMessenger.of(
          context,
        ).showSnackBar(const SnackBar(content: Text('Varijanta je sačuvana.')));
        Navigator.pop(context, true);
      }
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: Text(widget.variant == null ? 'Nova varijanta' : 'Uredi varijantu'),
    content: SizedBox(
      width: 400,
      child: Form(
        key: _form,
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextFormField(
                controller: _sku,
                maxLength: 80,
                decoration: const InputDecoration(
                  labelText: 'SKU — oznaka artikla',
                ),
                validator: (v) => v == null || v.trim().isEmpty
                    ? 'Unesite oznaku artikla (do 80 znakova).'
                    : null,
              ),
              const SizedBox(height: 12),
              if (widget.isSki)
                TextFormField(
                  controller: _lengthCm,
                  decoration: const InputDecoration(
                    labelText: 'Dužina skije (cm)',
                    hintText: 'npr. 165',
                  ),
                  keyboardType: TextInputType.number,
                  validator: (v) {
                    final value = int.tryParse(v?.trim() ?? '');
                    return value == null || value < 50 || value > 250
                        ? 'Unesite dužinu od 50 do 250 cm.'
                        : null;
                  },
                )
              else
                TextFormField(
                  controller: _sizeLabel,
                  maxLength: 120,
                  decoration: const InputDecoration(labelText: 'Veli\u010dina ili oznaka varijante', hintText: 'npr. 42, M ili 155 cm'),
                  validator: (v) => v == null || v.trim().isEmpty ? 'Unesite veli\u010dinu ili oznaku.' : null,
                ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _price,
                decoration: const InputDecoration(
                  labelText: 'Cijena u EUR',
                  hintText: 'npr. 49,99',
                ),
                keyboardType: const TextInputType.numberWithOptions(
                  decimal: true,
                ),
                validator: (v) =>
                    v == null ||
                        !RegExp(r'^\d{1,9}([.,]\d{1,2})?$').hasMatch(v.trim())
                    ? 'Unesite iznos od 0 do 999999999,99 s najviše dvije decimale.'
                    : null,
              ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _rentalRate,
                decoration: const InputDecoration(
                  labelText: 'Cijena najma po danu u EUR',
                  hintText: '0 znači da se varijanta ne iznajmljuje',
                ),
                keyboardType: const TextInputType.numberWithOptions(
                  decimal: true,
                ),
                validator: (v) =>
                    v == null ||
                        !RegExp(r'^\d{1,9}([.,]\d{1,2})?$').hasMatch(v.trim())
                    ? 'Unesite iznos od 0 do 999999999,99 s najviše dvije decimale.'
                    : null,
              ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _stock,
                decoration: const InputDecoration(
                  labelText: 'Prodajna zaliha',
                  hintText: 'npr. 10',
                ),
                keyboardType: TextInputType.number,
                validator: (v) {
                  final value = int.tryParse(v?.trim() ?? '');
                  return value == null || value < 0 || value > 2147483647
                      ? 'Unesite cijeli broj od 0 do 2147483647.'
                      : null;
                },
              ),
              if (_error != null) ...[
                const SizedBox(height: 12),
                Text(
                  _error!,
                  style: TextStyle(color: Theme.of(context).colorScheme.error),
                ),
              ],
            ],
          ),
        ),
      ),
    ),
    actions: [
      TextButton(
        onPressed: _saving ? null : () => Navigator.pop(context, false),
        child: const Text('Odustani'),
      ),
      FilledButton(
        onPressed: _saving ? null : _save,
        child: Text(_saving ? 'Čuvanje...' : 'Sačuvaj'),
      ),
    ],
  );
}
