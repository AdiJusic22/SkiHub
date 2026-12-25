part of 'main.dart';

class CatalogPage extends StatefulWidget {
  const CatalogPage({super.key, required this.api, required this.name, required this.onLogout});
  final SkiHubApi api;
  final String name;
  final VoidCallback? onLogout;
  @override
  State<CatalogPage> createState() => _CatalogPageState();
}

class _CatalogPageState extends State<CatalogPage> {
  final _search = TextEditingController();
  int _tab = 0;
  int _page = 1;
  int _total = 0;
  bool _loading = true;
  String? _error;
  List<Map<String, dynamic>> _items = [];
  final Map<int, Future<Uint8List?>> _photos = {};
  String get _resource => ['products', 'categories'][_tab];
  String get _title => ['Proizvodi', 'Kategorije'][_tab];

  @override
  void initState() { super.initState(); _load(); }
  @override
  void dispose() { _search.dispose(); super.dispose(); }

  Future<void> _load() async {
    setState(() { _loading = true; _error = null; });
    try {
      final uri = Uri(path: '/api/catalog/$_resource', queryParameters: {
        'page': '$_page', 'pageSize': '20', if (_search.text.trim().isNotEmpty) 'search': _search.text.trim(),
      });
      final response = await widget.api._request('GET', uri.toString());
      if (!mounted) return;
      setState(() {
        _items = (response['items'] as List).cast<Map<String, dynamic>>();
        _total = response['totalCount'] as int;
      });
    } on ApiException catch (e) {
      if (!mounted) return;
      if (e.statusCode == 401) {
        ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Sesija je istekla. Prijavite se ponovo.')));
        widget.onLogout?.call();
      } else {
        setState(() => _error = e.message);
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<List<Map<String, dynamic>>> _allLookups(String type) async {
    final items = <Map<String, dynamic>>[];
    var page = 1;
    while (true) {
      final result = await widget.api._request('GET', '/api/catalog/$type?page=$page&pageSize=100');
      items.addAll((result['items'] as List).cast<Map<String, dynamic>>());
      if (items.length >= (result['totalCount'] as int)) return items;
      page++;
    }
  }

  Future<void> _edit([Map<String, dynamic>? item]) async {
    try {
      List<Map<String, dynamic>> categories = [], brands = [];
      if (_tab == 0) {
        categories = await _allLookups('categories');
        if (item != null) brands = await _brandsForCategory(item['categoryId'] as int);
        if (!mounted) return;
        if (categories.isEmpty) {
          ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Prvo dodajte barem jednu kategoriju.')));
          return;
        }
      }
      if (!mounted) return;
      final changed = await showDialog<bool>(context: context, builder: (_) => CatalogEditDialog(
        api: widget.api, resource: _resource, item: item, categories: categories, brands: brands));
      if (changed == true && mounted) { _page = 1; await _load(); }
    } on ApiException catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  Future<List<Map<String, dynamic>>> _brandsForCategory(int categoryId) async {
    final result = await widget.api._request('GET', '/api/catalog/brands?categoryId=$categoryId&page=1&pageSize=100');
    return (result['items'] as List).cast<Map<String, dynamic>>();
  }

  Future<void> _delete(Map<String, dynamic> item) async {
    final confirmed = await showDialog<bool>(context: context, builder: (context) => AlertDialog(
      title: const Text('Potvrda brisanja'),
      content: Text('Obrisati „${item['name']}“?'),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Odustani')),
        FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('Obriši')),
      ],
    ));
    if (confirmed != true || !mounted) return;
    try {
      await widget.api._request('DELETE', '/api/catalog/$_resource/${item['id']}');
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Zapis je obrisan.')));
      if (_items.length == 1 && _page > 1) _page--;
      await _load();
    } on ApiException catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  Future<void> _choosePhoto(Map<String, dynamic> item) async {
    try {
      const group = XTypeGroup(label: 'Slike', extensions: ['jpg', 'jpeg', 'png']);
      final file = await openFile(acceptedTypeGroups: [group]);
      if (file == null) return;
      if (await file.length() > 2 * 1024 * 1024) throw ApiException('Slika smije biti velika najviše 2 MB.');
      final bytes = await file.readAsBytes();
      final png = bytes.length >= 8 && bytes[0] == 137 && bytes[1] == 80 && bytes[2] == 78 && bytes[3] == 71 &&
          bytes[4] == 13 && bytes[5] == 10 && bytes[6] == 26 && bytes[7] == 10;
      final jpg = bytes.length >= 3 && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
      if (!png && !jpg) throw ApiException('Odaberite ispravnu PNG ili JPEG sliku.');
      final id = item['id'] as int;
      await widget.api.uploadPhoto(id, bytes, png ? 'image/png' : 'image/jpeg');
      _photos.remove(id);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Slika je sačuvana.')));
      await _load();
    } on ApiException catch (e) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    } on FileSystemException {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Datoteku nije moguće pročitati.')));
    }
  }

  Future<void> _showVariants(Map<String, dynamic> item) async {
    await showDialog<void>(context: context, builder: (_) => VariantsDialog(api: widget.api, product: item));
    if (mounted) await _load();
  }

  Future<void> _manageCategoryBrands(Map<String, dynamic> category) async {
    await showDialog<void>(context: context, builder: (_) => CategoryBrandsDialog(api: widget.api, category: category));
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const Text('Prodaja'), actions: [
      const ThemeToggleButton(),
      Center(child: Text(widget.name)), const SizedBox(width: 16),
      TextButton.icon(onPressed: widget.onLogout, icon: const Icon(Icons.logout), label: const Text('Odjavi se')),
      const SizedBox(width: 16),
    ]),
    body: Row(children: [
      NavigationRail(
        selectedIndex: _tab, labelType: NavigationRailLabelType.all,
        onDestinationSelected: (index) {
          setState(() { _tab = index; _page = 1; _search.clear(); _items = []; });
          _load();
        },
        destinations: const [
          NavigationRailDestination(icon: Icon(Icons.inventory_2_outlined), label: Text('Proizvodi')),
          NavigationRailDestination(icon: Icon(Icons.category_outlined), label: Text('Kategorije')),
        ],
      ),
      const VerticalDivider(width: 1),
      Expanded(child: Padding(padding: const EdgeInsets.all(24), child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Row(children: [
          Expanded(child: Text(_title, style: Theme.of(context).textTheme.headlineSmall)),
          FilledButton.icon(onPressed: _loading ? null : () => _edit(), icon: const Icon(Icons.add), label: const Text('Dodaj')),
        ]),
        const SizedBox(height: 20),
        Row(children: [
          Expanded(child: TextField(controller: _search,
            decoration: const InputDecoration(labelText: 'Pretraga po nazivu', prefixIcon: Icon(Icons.search)),
            onSubmitted: (_) { _page = 1; _load(); })),
          const SizedBox(width: 12),
          FilledButton.tonal(onPressed: _loading ? null : () { _page = 1; _load(); }, child: const Text('Pretraži')),
        ]),
        const SizedBox(height: 20),
        if (_error != null) Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error)),
        Expanded(child: _loading ? const Center(child: CircularProgressIndicator()) : _items.isEmpty
          ? const Center(child: Text('Nema rezultata.'))
          : _tab == 0 ? LayoutBuilder(builder: (context, constraints) {
              final columns = (constraints.maxWidth / 270).floor().clamp(1, 4);
              return GridView.builder(itemCount: _items.length,
                gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                  crossAxisCount: columns, mainAxisSpacing: 12, crossAxisSpacing: 12, mainAxisExtent: 300),
                itemBuilder: (context, index) {
                  final item = _items[index];
                  final id = item['id'] as int;
                  final price = item['minPrice'] as num?;
                  return Card(child: Padding(padding: const EdgeInsets.all(12), child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start, children: [
                      Expanded(child: SizedBox(width: double.infinity, child: ClipRRect(
                        borderRadius: BorderRadius.circular(8),
                        child: item['hasPhoto'] == true
                          ? FutureBuilder<Uint8List?>(future: _photos.putIfAbsent(id, () => widget.api.getPhoto(id)),
                              builder: (context, snapshot) => snapshot.hasData
                                ? Image.memory(snapshot.data!, fit: BoxFit.cover,
                                    errorBuilder: (_, _, _) => const Center(child: Icon(Icons.broken_image_outlined, size: 42)))
                                : const Center(child: Icon(Icons.image_outlined, size: 42)))
                          : const ColoredBox(color: Color(0xffe9f0f3), child: Center(child: Icon(Icons.image_outlined, size: 42))),
                      ))),
                      const SizedBox(height: 8),
                      Text(item['name'] as String, maxLines: 1, overflow: TextOverflow.ellipsis, style: Theme.of(context).textTheme.titleMedium),
                      Text('${item['category']} · ${item['brand']}', maxLines: 1, overflow: TextOverflow.ellipsis),
                      Text(price == null ? 'Cijena nije unesena' : 'Od ${price.toStringAsFixed(2)} EUR · zaliha: ${item['totalStock']}'),
                      Wrap(spacing: 4, children: [
                        TextButton(onPressed: () => _choosePhoto(item), child: const Text('Slika')),
                        TextButton(onPressed: () => _showVariants(item), child: const Text('Varijante')),
                    IconButton(tooltip: 'Uredi', onPressed: () => _edit(item), icon: const Icon(Icons.edit_outlined)),
                      ]),
                    ],
                  )));
                });
            })
          : ListView.separated(itemCount: _items.length, separatorBuilder: (_, _) => const Divider(height: 1),
              itemBuilder: (context, index) {
                final item = _items[index];
                return ListTile(title: Text(item['name'] as String),
                  subtitle: _tab == 0 ? Text('${item['category']} · ${item['brand']}') : null,
                  trailing: Row(mainAxisSize: MainAxisSize.min, children: [
                    IconButton(tooltip: 'Uredi', onPressed: () => _edit(item), icon: const Icon(Icons.edit_outlined)),
                    if (_tab != 0) IconButton(tooltip: 'Obriši', onPressed: () => _delete(item), icon: const Icon(Icons.delete_outline)),
                  ]));
              })),
        Row(mainAxisAlignment: MainAxisAlignment.end, children: [
          Text('Ukupno: $_total'),
          IconButton(tooltip: 'Prethodna stranica', onPressed: !_loading && _page > 1 ? () { _page--; _load(); } : null, icon: const Icon(Icons.chevron_left)),
          Text('$_page'),
          IconButton(tooltip: 'Sljedeća stranica', onPressed: !_loading && _page * 20 < _total ? () { _page++; _load(); } : null, icon: const Icon(Icons.chevron_right)),
        ]),
      ]))),
    ]),
  );
}

class CatalogEditDialog extends StatefulWidget {
  const CatalogEditDialog({super.key, required this.api, required this.resource, required this.item, required this.categories, required this.brands});
  final SkiHubApi api;
  final String resource;
  final Map<String, dynamic>? item;
  final List<Map<String, dynamic>> categories, brands;
  @override
  State<CatalogEditDialog> createState() => _CatalogEditDialogState();
}

class _CatalogEditDialogState extends State<CatalogEditDialog> {
  final _form = GlobalKey<FormState>();
  late final TextEditingController _name;
  final Map<String, TextEditingController> _specs = {};
  int? _categoryId, _brandId;
  late List<Map<String, dynamic>> _brands;
  bool _saving = false;
  bool _loadingBrands = false;
  String? _error;
  @override
  void initState() {
    super.initState();
    _name = TextEditingController(text: widget.item?['name'] as String? ?? '');
    _categoryId = widget.item?['categoryId'] as int?;
    _brandId = widget.item?['brandId'] as int?;
    final initialSpecs = (widget.item?['specifications'] as Map?)?.cast<String, dynamic>() ?? {};
    for (final key in _specKeys(_categoryId)) { _specs[key] = TextEditingController(text: initialSpecs[key]?.toString() ?? ''); }
    _brands = List<Map<String, dynamic>>.from(widget.brands);
  }
  @override
  void dispose() { _name.dispose(); for (final controller in _specs.values) { controller.dispose(); } super.dispose(); }

  List<String> _specKeys(int? categoryId) => switch (categoryId) {
    1 => ['Tip skije', 'Nivo skija\u0161a', '\u0160irina struka (mm)', 'Radijus (m)'],
    2 => ['Flex', '\u0160irina kalupa (mm)', 'Kompatibilnost \u0111ona'],
    3 => ['Konstrukcija', 'Ventilacija', 'Sistem pode\u0161avanja'],
    4 => ['Materijal', 'Tip ru\u010dke', 'Tip krplje'],
    5 => ['Materijal', 'Vodootpornost', 'Izolacija'],
    6 => ['Boja stakla', 'UV za\u0161tita', 'Namjena'],
    _ => [],
  };

  Future<void> _selectCategory(int? value) async {
    for (final controller in _specs.values) { controller.dispose(); }
    _specs.clear();
    for (final key in _specKeys(value)) { _specs[key] = TextEditingController(); }
    setState(() { _categoryId = value; _brandId = null; _brands = []; _loadingBrands = value != null; });
    if (value == null) return;
    try {
      final result = await widget.api._request('GET', '/api/catalog/brands?categoryId=$value&page=1&pageSize=100');
      if (!mounted) return;
      setState(() => _brands = (result['items'] as List).cast<Map<String, dynamic>>());
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    } finally {
      if (mounted) setState(() => _loadingBrands = false);
    }
  }

  Future<void> _addBrand() async {
    if (_categoryId == null) return;
    final controller = TextEditingController();
    final name = await showDialog<String>(context: context, builder: (context) => AlertDialog(
      title: const Text('Dodaj brend za kategoriju'),
      content: TextField(controller: controller, autofocus: true, maxLength: 120,
        decoration: const InputDecoration(labelText: 'Naziv brenda'),
        onSubmitted: (value) => Navigator.pop(context, value.trim())),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: const Text('Odustani')),
        FilledButton(onPressed: () => Navigator.pop(context, controller.text.trim()), child: const Text('Dodaj')),
      ],
    ));
    controller.dispose();
    if (name == null || name.trim().isEmpty || !mounted) return;
    try {
      final result = await widget.api._request('POST', '/api/catalog/brands',
        body: {'name': name.trim(), 'categoryId': _categoryId});
      if (!mounted) return;
      final id = result['id'] as int;
      setState(() {
        if (!_brands.any((brand) => brand['id'] == id)) _brands.add({'id': id, 'name': name.trim()});
        _brandId = id;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    }
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    setState(() { _saving = true; _error = null; });
    final editing = widget.item != null;
    try {
      await widget.api._request(editing ? 'PUT' : 'POST',
        '/api/catalog/${widget.resource}${editing ? '/${widget.item!['id']}' : ''}',
        body: {'name': _name.text.trim(), if (widget.resource == 'products') ...{'categoryId': _categoryId, 'brandId': _brandId, 'specifications': {for (final e in _specs.entries) if (e.value.text.trim().isNotEmpty) e.key: e.value.text.trim()}}});
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Podaci su uspješno sačuvani.')));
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
    title: Text(widget.item == null ? 'Dodavanje' : 'Uređivanje'),
    content: SizedBox(width: 400, child: Form(key: _form, child: SingleChildScrollView(child: Column(mainAxisSize: MainAxisSize.min, children: [
      TextFormField(controller: _name, maxLength: widget.resource == 'products' ? 200 : 120,
        decoration: const InputDecoration(labelText: 'Naziv'),
        validator: (v) => v == null || v.trim().isEmpty ? 'Unesite naziv.' : null),
      if (widget.resource == 'products') ...[
        const SizedBox(height: 16),
        DropdownButtonFormField<int>(initialValue: _categoryId,
          decoration: const InputDecoration(labelText: 'Kategorija'),
          items: widget.categories.map((x) => DropdownMenuItem<int>(value: x['id'] as int, child: Text(x['name'] as String))).toList(),
          onChanged: _selectCategory, validator: (v) => v == null ? 'Odaberite kategoriju.' : null),
        const SizedBox(height: 16),
        Row(children: [
          Expanded(child: DropdownButtonFormField<int>(initialValue: _brands.any((x) => x['id'] == _brandId) ? _brandId : null,
            isExpanded: true,
            decoration: const InputDecoration(labelText: 'Brend'),
            items: _brands.map((x) => DropdownMenuItem<int>(value: x['id'] as int, child: Text(x['name'] as String, overflow: TextOverflow.ellipsis))).toList(),
            onChanged: _loadingBrands ? null : (v) => setState(() => _brandId = v),
            validator: (v) => v == null ? 'Odaberite brend.' : null)),
          IconButton(tooltip: 'Dodaj brend za ovu kategoriju', onPressed: _categoryId == null || _loadingBrands ? null : _addBrand,
            icon: const Icon(Icons.add_business_outlined)),
        ]),
        if (_specs.isNotEmpty) ...[
          const SizedBox(height: 18),
          Align(alignment: Alignment.centerLeft, child: Text('Specifikacije', style: Theme.of(context).textTheme.titleSmall)),
          const SizedBox(height: 8),
          for (final entry in _specs.entries) ...[TextFormField(controller: entry.value, maxLength: 120, decoration: InputDecoration(labelText: entry.key)), const SizedBox(height: 8)],
        ],
        if (_loadingBrands) const LinearProgressIndicator(),
        if (_categoryId != null && !_loadingBrands && _brands.isEmpty)
          Align(alignment: Alignment.centerLeft, child: TextButton.icon(
            onPressed: _addBrand, icon: const Icon(Icons.add),
            label: const Text('Dodaj prvi brend za ovu kategoriju'))),
      ],
      if (_error != null) ...[const SizedBox(height: 12), Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error))],
    ])))),
    actions: [
      TextButton(onPressed: _saving ? null : () => Navigator.pop(context, false), child: const Text('Odustani')),
      FilledButton(onPressed: _saving ? null : _save, child: Text(_saving ? 'Čuvanje...' : 'Sačuvaj')),
    ],
  );
}

class CategoryBrandsDialog extends StatefulWidget {
  const CategoryBrandsDialog({super.key, required this.api, required this.category});
  final SkiHubApi api;
  final Map<String, dynamic> category;
  @override
  State<CategoryBrandsDialog> createState() => _CategoryBrandsDialogState();
}

class _CategoryBrandsDialogState extends State<CategoryBrandsDialog> {
  List<Map<String, dynamic>> _brands = [];
  bool _loading = true;
  String? _error;
  @override
  void initState() { super.initState(); _load(); }
  Future<void> _load() async {
    try {
      final response = await widget.api._request('GET', '/api/catalog/brands?categoryId=${widget.category['id']}&page=1&pageSize=100');
      if (mounted) setState(() => _brands = (response['items'] as List).cast<Map<String, dynamic>>());
    } on ApiException catch (e) { if (mounted) setState(() => _error = e.message); }
    finally { if (mounted) setState(() => _loading = false); }
  }
  Future<void> _add() async {
    final controller = TextEditingController();
    final name = await showDialog<String>(context: context, builder: (context) => AlertDialog(
      title: const Text('Dodaj marku u kategoriju'),
      content: TextField(controller: controller, autofocus: true, maxLength: 120, decoration: const InputDecoration(labelText: 'Naziv marke')),
      actions: [TextButton(onPressed: () => Navigator.pop(context), child: const Text('Odustani')), FilledButton(onPressed: () => Navigator.pop(context, controller.text.trim()), child: const Text('Dodaj'))],
    ));
    controller.dispose();
    if (name == null || name.isEmpty) return;
    try {
      await widget.api._request('POST', '/api/catalog/brands', body: {'name': name, 'categoryId': widget.category['id']});
      if (mounted) { setState(() { _loading = true; _error = null; }); await _load(); }
    } on ApiException catch (e) { if (mounted) setState(() => _error = e.message); }
  }
  @override
  Widget build(BuildContext context) => AlertDialog(
    title: Text('Marke: ${widget.category['name']}'),
    content: SizedBox(width: 420, child: _loading ? const Center(child: CircularProgressIndicator()) : Column(mainAxisSize: MainAxisSize.min, crossAxisAlignment: CrossAxisAlignment.start, children: [
      if (_error != null) Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error)),
      if (_brands.isEmpty) const Text('Još nema dodanih marki za ovu kategoriju.'),
      Wrap(spacing: 8, runSpacing: 8, children: _brands.map((brand) => Chip(label: Text(brand['name'] as String))).toList()),
    ])),
    actions: [TextButton.icon(onPressed: _add, icon: const Icon(Icons.add), label: const Text('Dodaj marku')), FilledButton(onPressed: () => Navigator.pop(context), child: const Text('Zatvori'))],
  );
}
