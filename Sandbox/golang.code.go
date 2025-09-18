package main

import "fmt"
import "strconv"
import "debug"

func simplePrint(a int, b int){
	fmt.Print(a, b);
}

func tupleReturn() (a, b int, c int) {
	return 1, 2, 3
}

/* comment */
func getStringWithNum(a ... int) (string) {
	//debug.Break();
	return "test" + strconv.Itoa(1);
}

func getStr(a, b int) (s string) {
	if a == 1 {
		s = "str1\n";
	} else {
		s = "str2\n";
	}

	return;
}

func testIn(a, b, c int) {
	fmt.Print(a, b, c)
}

func main() {
	i := 0
	for i < 10 {
		fmt.Print(i)
		i++
	}

	fmt.Print("\n");

	debug.Break();

	s := "abcd"
	for index, c := range s {
		fmt.Print(index, ":", c, "\n")
	}
}


